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
			public int SystemID;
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
					SystemID = fleet.SystemID,
					Duration = mission.Duration,
					Species = game.GameDatabase.GetEvacuees(mission.ID),
					Ships = EvacueesInBattle.GetColonizers(game, fleet.ID)
				};
			}
		}

		public void Settle(GameSession game)
		{
			GameDatabase db = game.GameDatabase;
			Dictionary<int, Load> after = new Dictionary<int, Load>();
			foreach (KeyValuePair<int, Load> pair in this._loads)
			{
				Load load = pair.Value;
				// Loa ships are rebuilt for a battle, so look in the fleet and its retreat as well as for the ships themselves.
				List<int> fleets = load.Ships.Select(x => db.GetShipInfo(x, false)).Where(x => x != null).Select(x => x.FleetID).ToList();
				fleets.Add(pair.Key);
				fleets.Add(game.MCCarryOverData.GetRetreatFleetID(load.SystemID, pair.Key));
				Dictionary<int, int> carriers = new Dictionary<int, int>();
				foreach (int fleetId in fleets.Distinct())
				{
					FleetInfo fleet = db.GetFleetInfo(fleetId);
					if (fleet == null || !fleet.IsNormalFleet || fleet.PlayerID != load.PlayerID)
						continue;
					List<int> ships = EvacueesInBattle.GetColonizers(game, fleetId);
					// Other fleets' ships can be in the same retreat.
					int count = fleetId == pair.Key ? ships.Count : ships.Count(x => load.Ships.Contains(x));
					carriers[fleetId] = count == 0 && !ships.Any(x => this._loads.Values.Any(y => y.Ships.Contains(x))) ? ships.Count : count;
				}
				int total = carriers.Values.Sum();
				if (total == 0)
					continue;
				foreach (KeyValuePair<int, int> carrier in carriers)
				{
					double share = (double)carrier.Value / (double)total;
					if (share > 0.0 || carrier.Key == pair.Key)
						EvacueesInBattle.Add(after, carrier.Key, load, share);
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

		private static void Add(Dictionary<int, Load> after, int fleetId, Load load, double share)
		{
			// Above 0 means an older save that didn't count who boarded, so there's nothing to share out.
			int duration = load.Duration > 0 ? (share > 0.0 ? load.Duration : 0) : (int)Math.Round((double)load.Duration * share);
			Dictionary<int, double> species = load.Species == null || share == 0.0 ? null : load.Species.ToDictionary(x => x.Key, x => x.Value * share);
			Load there;
			if (!after.TryGetValue(fleetId, out there) || there.Duration == 0)
			{
				after[fleetId] = new Load() { Duration = duration, Species = species };
				return;
			}
			if (duration == 0)
				return;
			there.Duration = there.Duration > 0 || duration > 0 ? 1 : there.Duration + duration;
			if (there.Species == null || species == null)
			{
				there.Species = null;
				return;
			}
			foreach (KeyValuePair<int, double> people in species)
			{
				double already;
				there.Species.TryGetValue(people.Key, out already);
				there.Species[people.Key] = already + people.Value;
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
			db.SetEvacuees(mission.ID, load.Species);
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
