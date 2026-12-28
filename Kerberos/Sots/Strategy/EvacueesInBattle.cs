using Kerberos.Sots.Data;
using Kerberos.Sots.StarFleet;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kerberos.Sots.Strategy
{
	// Battles split fleets, replace their missions and swap their ships, and any of that would lose the people an
	// evacuation has on board. So note who's where before a turn's battles, and sort it out once they're all over.
	internal class EvacueesInBattle
	{
		private class Load
		{
			public int PlayerID;
			public int Duration;
			public Dictionary<int, double> Species;
			public List<int> Ships;
		}

		private readonly Dictionary<int, Load> _loads = new Dictionary<int, Load>();

		public void Note(GameSession game)
		{
			this._loads.Clear();
			foreach (MissionInfo mission in game.GameDatabase.GetMissionInfos().Where(x => x.Type == MissionType.EVACUATE || x.Type == MissionType.RETURN || x.Type == MissionType.RETREAT).ToList())
			{
				FleetInfo fleet = game.GameDatabase.GetFleetInfo(mission.FleetID);
				if (fleet == null || !Kerberos.Sots.StarFleet.StarFleet.HasEvacuees(game.GameDatabase, mission))
					continue;
				this._loads[fleet.ID] = new Load()
				{
					PlayerID = fleet.PlayerID,
					Duration = mission.Duration,
					Species = game.GameDatabase.GetEvacuees(mission.ID),
					Ships = EvacueesInBattle.GetColonizers(game, fleet.ID)
				};
			}
		}

		// Loa ships are rebuilt for a battle, and the new ones have new IDs.
		public void NoteRebuilt(GameSession game, int fleetId)
		{
			Load load;
			if (this._loads.TryGetValue(fleetId, out load))
				load.Ships = EvacueesInBattle.GetColonizers(game, fleetId);
		}

		public void Settle(GameSession game)
		{
			GameDatabase db = game.GameDatabase;
			Dictionary<int, Load> after = new Dictionary<int, Load>();
			foreach (KeyValuePair<int, Load> pair in this._loads)
			{
				Load load = pair.Value;
				if (load.Ships.Count == 0)
					continue;
				// How many of its transports are left, and in which fleets.
				Dictionary<int, int> carriers = new Dictionary<int, int>();
				if (db.GetFleetInfo(pair.Key) != null)
					carriers[pair.Key] = 0;
				foreach (ShipInfo ship in load.Ships.Select(x => db.GetShipInfo(x, false)).Where(x => x != null))
				{
					FleetInfo fleet = db.GetFleetInfo(ship.FleetID);
					if (fleet == null || !fleet.IsNormalFleet || fleet.PlayerID != load.PlayerID)
						continue;
					int count;
					carriers.TryGetValue(fleet.ID, out count);
					carriers[fleet.ID] = count + 1;
				}
				int total = carriers.Values.Sum();
				double room = (double)total * (double)game.AssetDatabase.EvacCivPerCol;
				// Above 0 means an older save that didn't count who boarded, and those are taken as full.
				double people = load.Duration > 0 ? room : Math.Min(room, -(double)load.Duration);
				foreach (KeyValuePair<int, int> carrier in carriers)
				{
					double share = total == 0 ? 0.0 : people * (double)carrier.Value / (double)total;
					EvacueesInBattle.Add(after, carrier.Key, share, load.Species == null ? null : load.Species.ToDictionary(x => x.Key, x => x.Value * share / load.Species.Values.Sum()));
				}
			}
			foreach (KeyValuePair<int, Load> pair in after)
				EvacueesInBattle.Board(game, pair.Key, pair.Value);
			this._loads.Clear();
		}

		private static List<int> GetColonizers(GameSession game, int fleetId)
		{
			return game.GameDatabase.GetShipInfoByFleetID(fleetId, false).ToList().Where(x => Kerberos.Sots.StarFleet.StarFleet.GetNumColonizationShips(game, new ShipInfo[] { x }) > 0).Select(x => x.ID).ToList();
		}

		// Ships from several fleets can end up in one.
		private static void Add(Dictionary<int, Load> after, int fleetId, double people, Dictionary<int, double> species)
		{
			Load there;
			if (!after.TryGetValue(fleetId, out there) || there.Duration == 0)
			{
				after[fleetId] = new Load() { Duration = -(int)Math.Round(people), Species = species };
				return;
			}
			if (people == 0.0)
				return;
			there.Duration -= (int)Math.Round(people);
			if (there.Species == null || species == null)
			{
				there.Species = null;
				return;
			}
			foreach (KeyValuePair<int, double> group in species)
			{
				double already;
				there.Species.TryGetValue(group.Key, out already);
				there.Species[group.Key] = already + group.Value;
			}
		}

		private static void Board(GameSession game, int fleetId, Load load)
		{
			GameDatabase db = game.GameDatabase;
			MissionInfo mission = db.GetMissionByFleetID(fleetId);
			if (mission == null)
			{
				if (load.Duration == 0)
					return;
				Kerberos.Sots.StarFleet.StarFleet.ForceReturnMission(db, db.GetFleetInfo(fleetId));
				mission = db.GetMissionByFleetID(fleetId);
			}
			bool loaded = Kerberos.Sots.StarFleet.StarFleet.HasEvacuees(db, mission);
			if (loaded ? mission.Duration == load.Duration : load.Duration == 0)
				return;
			mission.Duration = load.Duration;
			db.UpdateMission(mission);
			db.SetEvacuees(mission.ID, load.Duration == 0 ? null : load.Species);
			List<WaypointInfo> waypoints = db.GetWaypointsByMissionID(mission.ID).ToList();
			if (load.Duration == 0 || waypoints.Any(x => x.Type == WaypointType.CheckEvacuate))
				return;
			// They get off as soon as the fleet is home, before it can disband.
			db.ClearWaypoints(mission.ID);
			foreach (WaypointInfo waypoint in waypoints)
			{
				db.InsertWaypoint(mission.ID, waypoint.Type, waypoint.SystemID);
				if (waypoint.Type == WaypointType.ReturnHome && !db.GetWaypointsByMissionID(mission.ID).Any(x => x.Type == WaypointType.CheckEvacuate))
					db.InsertWaypoint(mission.ID, WaypointType.CheckEvacuate, new int?());
			}
		}
	}
}
