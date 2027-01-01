using Kerberos.Sots.Data;
using Kerberos.Sots.GameStates;
using Kerberos.Sots.ShipFramework;
using Kerberos.Sots.StarFleet;
using Kerberos.Sots.Strategy;
using Kerberos.Sots.Strategy.InhabitedPlanet;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kerberos.Sots.UI
{
	// Says why a mission is gray in a system's menu. It follows the checks in StarFleet.CollectAvailableFleets and changes none of them.
	// WrongSystem only looks at what the player knows. Otherwise two systems out of reach could say different things,
	// and that would give away who lives there.
	internal class MissionReasons
	{
		private readonly Dictionary<int, float> _distances = new Dictionary<int, float>();
		private readonly App _app;
		private readonly GameSession _game;
		private readonly GameDatabase _db;
		private readonly int _player;
		private readonly int _system;
		private readonly bool _loa;
		private readonly List<FleetInfo> _fleets;

		public MissionReasons(App app, int systemId)
		{
			this._app = app;
			this._game = app.Game;
			this._db = app.GameDatabase;
			this._player = app.LocalPlayer.ID;
			this._system = systemId;
			this._loa = app.LocalPlayer.Faction.Name == "loa";
			this._fleets = this._db.GetFleetInfosByPlayerID(this._player, FleetType.FL_NORMAL).Where<FleetInfo>((Func<FleetInfo, bool>)(x => !Kerberos.Sots.StarFleet.StarFleet.IsGardenerFleet(this._game, x))).ToList<FleetInfo>();
		}

		// Empty if there's nothing useful to say.
		public string Why(MissionType type)
		{
			return this.WrongSystem(type) ?? this.NoFleet(type) ?? this.Unseen(type) ?? "";
		}

		private static string Text(string name, params object[] values)
		{
			return string.Format(App.Localize("@UI_MISSIONREASON_" + name), values);
		}

		private string WrongSystem(MissionType type)
		{
			bool mine = this._db.GetColonyInfosForSystem(this._system).Any<ColonyInfo>((Func<ColonyInfo, bool>)(x => x.PlayerID == this._player));
			switch (type)
			{
				case MissionType.SURVEY:
					return this._db.CanSurvey(this._player, this._system) ? null : MissionReasons.Text("SURVEYED");
				case MissionType.COLONIZATION:
					if (this._db.GetLastTurnExploredByPlayer(this._player, this._system) < 1)
						return MissionReasons.Text("SURVEY_FIRST");
					int hazard = this._db.GetStratModifier<int>(StratModifiers.MaxColonizableHazard, this._player);
					return this._db.GetStarSystemPlanets(this._system).ToList<int>().Any<int>((Func<int, bool>)(x => this._db.CanColonizePlanet(this._player, x, hazard))) ? null : MissionReasons.Text("NO_PLANET");
				case MissionType.EVACUATE:
					return StarSystemDetailsUI.CollectPlanetListItemsForEvacuateMission(this._app, this._system, this._player).Any<int>() ? null : MissionReasons.Text("NO_CIVILIANS");
				case MissionType.SUPPORT:
					return this._db.CanSupport(this._player, this._system) ? null : MissionReasons.Text("NO_SUPPORT");
				case MissionType.RELOCATION:
					if (this._db.GetSystemSupportedCruiserEquivalent(this._game, this._system, this._player) <= 0)
						return MissionReasons.Text("NO_BASE");
					return this._db.CanRelocate(this._game, this._player, this._system) ? null : MissionReasons.Text("BASE_FULL");
				case MissionType.PATROL:
					return this._db.CanPatrol(this._player, this._system) ? null : MissionReasons.Text("NOT_YOURS");
				case MissionType.INTERDICTION:
					return this._db.CanInterdict(this._player, this._system) ? null : MissionReasons.Text("NOBODY_TO_BLOCKADE");
				case MissionType.STRIKE:
					return mine ? MissionReasons.Text("YOURS") : null;
				case MissionType.INVASION:
					return this._db.CanInvade(this._player, this._system) ? null : MissionReasons.Text("NOBODY_TO_INVADE");
				case MissionType.PIRACY:
					if (!this._db.GetStratModifier<bool>(StratModifiers.AllowPrivateerMission, this._player, false))
						return MissionReasons.Text("NEEDS_TECH", App.Localize("@TECH_NAME_CCC_Commerce_Raiding"));
					if (this._db.GetMissionsBySystemDest(this._system).Any<MissionInfo>((Func<MissionInfo, bool>)(x => x.Type == MissionType.PIRACY && this._fleets.Any<FleetInfo>((Func<FleetInfo, bool>)(y => y.ID == x.FleetID)))))
						return MissionReasons.Text("ALREADY_RAIDING");
					return this._db.SystemContainsEnemyColony(this._player, this._system) ? null : MissionReasons.Text("NOBODY_TO_RAID");
				case MissionType.CONSTRUCT_STN:
					if (!this._db.IsSurveyed(this._player, this._system))
						return MissionReasons.Text("SURVEY_FIRST");
					if (this._db.SystemContainsEnemyColony(this._player, this._system) && !mine && !StarMapState.SystemHasIndependentColony(this._game, this._system))
						return MissionReasons.Text("NOT_YOURS_TO_BUILD");
					if (!mine && !StarMapState.SystemHasIndependentColony(this._game, this._system) && !this._db.GetStratModifier<bool>(StratModifiers.AllowDeepSpaceConstruction, this._player))
						return MissionReasons.Text("NO_COLONY_TO_BUILD");
					if (this._db.CanConstructStation(this._app, this._player, this._system, this._app.LocalPlayer.Faction.CanUseGate()) && Kerberos.Sots.GameStates.StarSystem.GetSystemCanSupportStations(this._game, this._system, this._player).Any<StationType>((Func<StationType, bool>)(x => x != StationType.DEFENCE)))
						return null;
					return MissionReasons.Text("NO_MORE_STATIONS");
				case MissionType.UPGRADE_STN:
					return this._game.GetUpgradableStations(this._db.GetStationForSystemAndPlayer(this._system, this._player).ToList<StationInfo>()).Count > 0 ? null : MissionReasons.Text("NO_UPGRADES");
				default:
					return null;
			}
		}

		// A fleet could get there, so the button being gray already says something's in the way.
		private string Unseen(MissionType type)
		{
			switch (type)
			{
				case MissionType.COLONIZATION:
					return MissionReasons.Text("NO_PLANET");
				case MissionType.STRIKE:
					return MissionReasons.Text("SURVEY_FIRST");
				default:
					return null;
			}
		}

		// The system is fine, so it's the fleets. Names what the most suitable ones are short of.
		private string NoFleet(MissionType type)
		{
			if (this._fleets.Count == 0)
				return MissionReasons.Text("NO_FLEETS");
			bool busy = false;
			bool tired = false;
			bool based = false;
			bool unfit = false;
			bool noRoute = false;
			FleetInfo nearest = null;
			float nearestRange = 0.0f;
			foreach (FleetInfo fleet in this._fleets)
			{
				if (this.IsBusy(type, this._db.GetMissionByFleetID(fleet.ID)))
					busy = true;
				else if ((type == MissionType.EVACUATE || type == MissionType.RELOCATION) && fleet.SupportingSystemID == this._system)
					based = true;
				else if (this.IsUnfit(type, fleet))
					unfit = true;
				else if (type == MissionType.CONSTRUCT_STN || type == MissionType.UPGRADE_STN)
					noRoute = true; // Any free fleet will do, however far away it is.
				else if (type == MissionType.RELOCATION)
					return null;
				else if (Kerberos.Sots.StarFleet.StarFleet.IsFleetExhausted(this._game, fleet))
					tired = true;
				else if (this.Distance(fleet) == float.MaxValue)
					noRoute = true;
				else
				{
					float range = Kerberos.Sots.StarFleet.StarFleet.GetFleetRange(this._game, fleet);
					if (this.Distance(fleet) <= range)
						return null;
					if (nearest == null || this.Distance(fleet) - range < this.Distance(nearest) - nearestRange)
					{
						nearest = fleet;
						nearestRange = range;
					}
				}
			}
			if (nearest != null)
			{
				// Rounded apart, so it never says a fleet can go exactly as far as it needs to.
				string distance = (Math.Ceiling((double)this.Distance(nearest) * 10.0) / 10.0).ToString("0.0");
				string reach = (Math.Floor((double)nearestRange * 10.0) / 10.0).ToString("0.0");
				return MissionReasons.Text(nearest.TurnsAway > 0 ? "OUT_OF_RANGE_AWAY" : "OUT_OF_RANGE", (object)nearest.Name, (object)distance, (object)reach);
			}
			if (tired)
				return MissionReasons.Text("TIRED");
			if (noRoute)
				return MissionReasons.Text("NO_ROUTE");
			if (unfit)
				return MissionReasons.Text(type == MissionType.RELOCATION ? "TOO_BIG" : (type == MissionType.PIRACY ? "TOO_LARGE_TO_RAID" : "NO_COLONIZER"), (object)Math.Max(this._db.GetRemainingSupportPoints(this._game, this._system, this._player), 0));
			if (based)
				return MissionReasons.Text(type == MissionType.RELOCATION ? "ALREADY_BASED" : "BASED_HERE");
			return busy ? MissionReasons.Text("BUSY") : null;
		}

		private bool IsBusy(MissionType type, MissionInfo mission)
		{
			if (mission == null)
				return false;
			// Fleets on patrol or on their way home can take on most missions.
			if (type == MissionType.RELOCATION || type == MissionType.PIRACY || (type == MissionType.CONSTRUCT_STN || type == MissionType.UPGRADE_STN))
				return true;
			if (mission.Type == MissionType.RETURN)
				return Kerberos.Sots.StarFleet.StarFleet.HasEvacuees(this._db, mission);
			return mission.Type != MissionType.PATROL;
		}

		private bool IsUnfit(MissionType type, FleetInfo fleet)
		{
			switch (type)
			{
				case MissionType.COLONIZATION:
				case MissionType.EVACUATE:
					return !this._loa && Kerberos.Sots.StarFleet.StarFleet.GetNumColonizationShips(this._game, fleet.ID) <= 0;
				case MissionType.RELOCATION:
					return !Kerberos.Sots.StarFleet.StarFleet.CanSystemSupportFleet(this._game, this._system, fleet.ID);
				case MissionType.PIRACY:
					return this._db.GetShipInfoByFleetID(fleet.ID, false).Any<ShipInfo>((Func<ShipInfo, bool>)(x =>
				   {
					   RealShipClasses? realShipClass = x.DesignInfo.GetRealShipClass();
					   return realShipClass == RealShipClasses.Dreadnought || realShipClass == RealShipClasses.Leviathan;
				   }));
				default:
					return false;
			}
		}

		private float Distance(FleetInfo fleet)
		{
			float distance;
			if (!this._distances.TryGetValue(fleet.ID, out distance))
			{
				int turns;
				Kerberos.Sots.StarFleet.StarFleet.GetBestTravelPath(this._game, fleet.ID, fleet.SystemID, this._system, out turns, out distance, false, new float?(), new float?());
				this._distances.Add(fleet.ID, distance);
			}
			return distance;
		}
	}
}
