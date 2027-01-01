using Kerberos.Sots.Data;
using Kerberos.Sots.GameStates;
using Kerberos.Sots.ShipFramework;
using Kerberos.Sots.StarFleet;
using Kerberos.Sots.StarMapElements;
using Kerberos.Sots.Strategy;
using Kerberos.Sots.Strategy.InhabitedPlanet;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kerberos.Sots.UI
{
	// Says why a mission is gray in a system's menu, and why a fleet isn't offered in the mission window. It follows the checks in StarFleet.CollectAvailableFleets and changes none of them.
	// WrongSystem only looks at what the player knows. Otherwise two systems out of reach could say different things,
	// and that would give away who lives there.
	internal class MissionReasons
	{
		// Why a fleet can't take a mission, in the order the window lists them.
		private enum Hitch
		{
			None,
			TooFar,
			Tired,
			Empty,
			Unfit,
			Based,
			InSpace,
			Busy,
			Unknown,
		}

		private const int MaxNames = 5;
		private HashSet<int> _seen;
		private readonly Dictionary<int, float> _seenDistances = new Dictionary<int, float>();
		private readonly Dictionary<int, float> _distances = new Dictionary<int, float>();
		private readonly Dictionary<int, float> _ranges = new Dictionary<int, float>();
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

		// For the mission window: the fleets it doesn't offer, by reason.
		public string CantGo(MissionType type, IEnumerable<int> offered, out int count)
		{
			List<FleetInfo> left = this._fleets.Where<FleetInfo>((Func<FleetInfo, bool>)(x => !offered.Contains<int>(x.ID))).ToList<FleetInfo>();
			count = left.Count;
			List<string> lines = new List<string>();
			foreach (IGrouping<Hitch, FleetInfo> group in left.GroupBy<FleetInfo, Hitch>((Func<FleetInfo, Hitch>)(x =>
		   {
			   Hitch hitch = this.Check(type, x);
			   return hitch == Hitch.None ? Hitch.Unknown : hitch;
		   })).OrderBy<IGrouping<Hitch, FleetInfo>, Hitch>((Func<IGrouping<Hitch, FleetInfo>, Hitch>)(x => x.Key)))
			{
				// Fleets often share a name. Out of range, each has its own distance, the nearest miss first.
				bool tooFar = group.Key == Hitch.TooFar;
				List<List<FleetInfo>> entries = (tooFar ? group.OrderBy<FleetInfo, float>((Func<FleetInfo, float>)(x => this.SeenDistance(x) - this.Range(x))).GroupBy<FleetInfo, string>((Func<FleetInfo, string>)(x => x.ID.ToString())) : group.GroupBy<FleetInfo, string>((Func<FleetInfo, string>)(x => x.Name))).Take<IGrouping<string, FleetInfo>>(MissionReasons.MaxNames).Select<IGrouping<string, FleetInfo>, List<FleetInfo>>((Func<IGrouping<string, FleetInfo>, List<FleetInfo>>)(x => x.ToList<FleetInfo>())).ToList<List<FleetInfo>>();
				string list = string.Join(", ", entries.Select<List<FleetInfo>, string>((Func<List<FleetInfo>, string>)(x =>
			   {
				   if (tooFar)
					   return MissionReasons.Text("FLEET_TRIP", (object)x[0].Name, (object)this.TripText(x[0]), (object)this.RangeText(x[0]));
				   return x.Count == 1 ? x[0].Name : x[0].Name + " x" + (object)x.Count;
			   })).ToArray<string>());
				int more = group.Count<FleetInfo>() - entries.Sum<List<FleetInfo>>((Func<List<FleetInfo>, int>)(x => x.Count));
				if (more > 0)
					list = MissionReasons.Text("AND_MORE", (object)list, (object)more);
				lines.Add(MissionReasons.Text(this.GroupText(type, group.Key), (object)list, (object)Math.Max(this._db.GetRemainingSupportPoints(this._game, this._system, this._player), 0)));
			}
			return string.Join("\n", lines.ToArray());
		}

		private string GroupText(MissionType type, Hitch hitch)
		{
			switch (hitch)
			{
				case Hitch.TooFar:
					return "LIST_TOO_FAR";
				case Hitch.Tired:
					return "LIST_TIRED";
				case Hitch.Empty:
					return "LIST_EMPTY";
				case Hitch.Based:
					return type == MissionType.EVACUATE ? "LIST_BASED_EVACUATE" : "LIST_BASED";
				case Hitch.InSpace:
					return "LIST_IN_SPACE";
				case Hitch.Busy:
					return "LIST_BUSY";
				case Hitch.Unfit:
					switch (type)
					{
						case MissionType.RELOCATION:
							return "LIST_TOO_BIG";
						case MissionType.PIRACY:
							return "LIST_TOO_LARGE_TO_RAID";
						case MissionType.GATE:
							return "LIST_NO_GATE_SHIP";
						case MissionType.DEPLOY_NPG:
							return "LIST_NO_CUBES";
						case MissionType.SPECIAL_CONSTRUCT_STN:
							return "LIST_NO_CONSTRUCTOR";
						default:
							return "LIST_NO_COLONIZER";
					}
				default:
					return "LIST_UNKNOWN";
			}
		}

		private static string Text(string name, params object[] values)
		{
			return string.Format(App.Localize("@UI_MISSIONREASON_" + name), values);
		}

		private string WrongSystem(MissionType type)
		{
			bool mine = this._db.GetColonyInfosForSystem(this._system).Any<ColonyInfo>((Func<ColonyInfo, bool>)(x => x.PlayerID == this._player));
			int? owner = this._db.GetSystemOwningPlayer(this._system);
			bool owned = owner.HasValue && owner.Value == this._player;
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
					return owned ? MissionReasons.Text("YOURS") : null;
				case MissionType.INVASION:
					return this._db.CanInvade(this._player, this._system) ? null : MissionReasons.Text("NOBODY_TO_INVADE");
				case MissionType.PIRACY:
					if (!this._db.GetStratModifier<bool>(StratModifiers.AllowPrivateerMission, this._player, false))
						return MissionReasons.Text("NEEDS_TECH", App.Localize("@TECH_NAME_CCC_Commerce_Raiding"));
					if (this.IsOnMyWay(MissionType.PIRACY))
						return MissionReasons.Text("ALREADY_RAIDING");
					if (owned)
						return MissionReasons.Text("YOURS");
					return this.KnowsOfOthers() ? null : MissionReasons.Text("NOBODY_TO_RAID");
				case MissionType.CONSTRUCT_STN:
					if (!this._db.IsSurveyed(this._player, this._system))
						return MissionReasons.Text("SURVEY_FIRST");
					// You live here, so you know who owns it.
					if (mine && owner.HasValue && !owned && !StarMapState.SystemHasIndependentColony(this._game, this._system))
						return MissionReasons.Text("NOT_YOURS_TO_BUILD");
					if (!mine && !this.KnowsOfColony(x => this._app.AssetDatabase.GetFaction(x.FactionID).IsIndependent()))
					{
						if (this.KnowsOfColony(x => x.ID != this._player))
							return MissionReasons.Text("NOT_YOURS_TO_BUILD");
						if (!this._db.GetStratModifier<bool>(StratModifiers.AllowDeepSpaceConstruction, this._player))
							return MissionReasons.Text("NO_COLONY_TO_BUILD");
					}
					// The checks below see new colonies that the player can't.
					if (!mine && !owned && !StarMap.IsInRange(this._db, this._player, this._system))
						return null;
					if (this._db.CanConstructStation(this._app, this._player, this._system, this._app.LocalPlayer.Faction.CanUseGate()) && Kerberos.Sots.GameStates.StarSystem.GetSystemCanSupportStations(this._game, this._system, this._player).Any<StationType>((Func<StationType, bool>)(x => x != StationType.DEFENCE)))
						return null;
					return MissionReasons.Text("NO_MORE_STATIONS");
				case MissionType.UPGRADE_STN:
					if (this._game.GetUpgradableStations(this._db.GetStationForSystemAndPlayer(this._system, this._player).ToList<StationInfo>()).Count <= 0)
						return MissionReasons.Text("NO_UPGRADES");
					// Upgrades are held to the same rule as new stations.
					return this._db.CanConstructStation(this._app, this._player, this._system, this._app.LocalPlayer.Faction.CanUseGate()) ? null : MissionReasons.Text("NO_COLONY_TO_UPGRADE");
				default:
					return null;
			}
		}

		// Anyone can be raided except you, teammates included.
		private bool KnowsOfOthers()
		{
			return this.KnowsOfColony(x => x.ID != this._player) || this._db.GetStationForSystem(this._system).Any<StationInfo>((Func<StationInfo, bool>)(x => x.PlayerID != this._player && x.DesignInfo.StationType == StationType.NAVAL)) && StarMap.IsInRange(this._db, this._player, this._system);
		}

		private bool KnowsOfColony(Func<PlayerInfo, bool> owner)
		{
			return this._db.GetStarSystemOrbitalObjectInfos(this._system).Any<OrbitalObjectInfo>((Func<OrbitalObjectInfo, bool>)(x =>
		   {
			   AIColonyIntel intel = this._db.GetColonyIntelForPlanet(this._player, x.ID);
			   return intel != null && owner(this._db.GetPlayerInfo(intel.OwningPlayerID));
		   }));
		}

		private bool IsOnMyWay(MissionType type)
		{
			return this._db.GetMissionsBySystemDest(this._system).Any<MissionInfo>((Func<MissionInfo, bool>)(x => x.Type == type && this._fleets.Any<FleetInfo>((Func<FleetInfo, bool>)(y => y.ID == x.FleetID))));
		}

		// A fleet could get there, so the button being gray already says something's in the way.
		// These only say what if it's the player's own doing. They may not know the rest.
		private string Unseen(MissionType type)
		{
			switch (type)
			{
				case MissionType.COLONIZATION:
					return MissionReasons.Text(this.IsOnMyWay(MissionType.COLONIZATION) ? "ALREADY_COLONIZING" : "NO_PLANET");
				case MissionType.CONSTRUCT_STN:
					return MissionReasons.Text("CANT_BUILD");
				case MissionType.PIRACY:
					return MissionReasons.Text("CANT_RAID");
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
			FleetInfo nearest = null;
			foreach (FleetInfo fleet in this._fleets)
			{
				switch (this.Check(type, fleet))
				{
					case Hitch.Busy:
						busy = true;
						break;
					case Hitch.Based:
						based = true;
						break;
					case Hitch.Unfit:
						unfit = true;
						break;
					case Hitch.Tired:
					case Hitch.Empty:
						tired = true;
						break;
					case Hitch.TooFar:
						if (nearest == null || this.SeenDistance(fleet) - this.Range(fleet) < this.SeenDistance(nearest) - this.Range(nearest))
							nearest = fleet;
						break;
					default:
						return null;
				}
			}
			if (nearest != null)
			{
				string tip = nearest.TurnsAway > 0 ? "TIP_AWAY" : (this._loa ? "TIP_ENGINES" : (this._app.LocalPlayer.Faction.CanUseGate() ? "TIP_GATE" : "TIP_ENDURANCE"));
				return MissionReasons.Text("OUT_OF_RANGE", (object)nearest.Name, (object)this.TripText(nearest), (object)this.RangeText(nearest)) + " " + MissionReasons.Text(tip);
			}
			if (tired)
				return MissionReasons.Text("TIRED");
			if (based && type == MissionType.EVACUATE)
				return MissionReasons.Text("BASED_HERE");
			if (unfit)
				return MissionReasons.Text(type == MissionType.RELOCATION ? "TOO_BIG" : (type == MissionType.PIRACY ? "TOO_LARGE_TO_RAID" : "NO_COLONIZER"), (object)Math.Max(this._db.GetRemainingSupportPoints(this._game, this._system, this._player), 0));
			if (based)
				return MissionReasons.Text("ALREADY_BASED");
			return busy ? MissionReasons.Text("BUSY") : null;
		}

		private Hitch Check(MissionType type, FleetInfo fleet)
		{
			bool basedHere = fleet.SupportingSystemID == this._system;
			if (this.IsBusy(type, this._db.GetMissionByFleetID(fleet.ID)))
				return Hitch.Busy;
			if (type == MissionType.RELOCATION && basedHere)
				return Hitch.Based;
			if (this.IsUnfit(type, fleet))
				return Hitch.Unfit;
			if (type == MissionType.EVACUATE && basedHere)
				return Hitch.Based;
			// Any free fleet will do for these, however far away it is.
			if (type == MissionType.CONSTRUCT_STN || type == MissionType.UPGRADE_STN || (type == MissionType.RELOCATION || type == MissionType.INTERCEPT) || type == MissionType.SPECIAL_CONSTRUCT_STN)
				return Hitch.None;
			if (type == MissionType.DEPLOY_NPG && fleet.SystemID == 0)
				return Hitch.InSpace;
			if (type != MissionType.PIRACY && Kerberos.Sots.StarFleet.StarFleet.IsFleetExhausted(this._game, fleet)) // Raids take tired fleets.
				return this._db.GetShipsByFleetID(fleet.ID).Any<int>() ? Hitch.Tired : Hitch.Empty; // A fleet with no ships has no endurance.
			return this.Distance(fleet) <= this.Range(fleet) ? Hitch.None : Hitch.TooFar;
		}

		private bool IsBusy(MissionType type, MissionInfo mission)
		{
			if (mission == null || type == MissionType.SPECIAL_CONSTRUCT_STN)
				return false;
			// Fleets on patrol or on their way home can take on most missions.
			if (type == MissionType.INTERCEPT || type == MissionType.RELOCATION || type == MissionType.PIRACY || (type == MissionType.CONSTRUCT_STN || type == MissionType.UPGRADE_STN))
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
				case MissionType.GATE:
					return !this._db.GetShipInfoByFleetID(fleet.ID, true).Any<ShipInfo>((Func<ShipInfo, bool>)(x => x.DesignInfo.Role == ShipRole.GATE));
				case MissionType.DEPLOY_NPG:
					DesignInfo accelerator = this._db.GetDesignInfosForPlayer(this._player).FirstOrDefault<DesignInfo>((Func<DesignInfo, bool>)(x => x.IsAccelerator()));
					return accelerator == null || Kerberos.Sots.StarFleet.StarFleet.GetFleetLoaCubeValue(this._game, fleet.ID) < ((IEnumerable<DesignSectionInfo>)accelerator.DesignSections).First<DesignSectionInfo>().ShipSectionAsset.ProductionCost;
				case MissionType.SPECIAL_CONSTRUCT_STN:
					return (double)Kerberos.Sots.StarFleet.StarFleet.GetConstructionPointsForFleet(this._game, fleet.ID) <= 0.0;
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

		// Rounded apart, so it never says a fleet can go exactly as far as it needs to.
		private string TripText(FleetInfo fleet)
		{
			return (Math.Ceiling((double)this.SeenDistance(fleet) * 10.0) / 10.0).ToString("0.0");
		}

		private string RangeText(FleetInfo fleet)
		{
			return (Math.Floor((double)this.Range(fleet) * 10.0) / 10.0).ToString("0.0");
		}

		private float Range(FleetInfo fleet)
		{
			float range;
			if (!this._ranges.TryGetValue(fleet.ID, out range))
			{
				range = Kerberos.Sots.StarFleet.StarFleet.GetFleetRange(this._game, fleet);
				this._ranges.Add(fleet.ID, range);
			}
			return range;
		}

		// Liir trips get longer with every star they pass, also stars that aren't on the map yet. Those only count for whether a fleet
		// can go. The number shown leaves them out, and is never less than the range.
		private float SeenDistance(FleetInfo fleet)
		{
			if (!this._app.LocalPlayer.Faction.CanUseGravityWell() || this._db.FleetHasCurvatureComp(fleet))
				return this.Distance(fleet);
			float distance;
			if (this._seenDistances.TryGetValue(fleet.ID, out distance))
				return distance;
			if (this._seen == null)
				this._seen = new HashSet<int>(this._db.GetVisibleStarSystemInfos(this._player).Select<StarSystemInfo, int>((Func<StarSystemInfo, int>)(x => x.ID)));
			MoveOrderInfo move = fleet.SystemID == 0 ? this._db.GetMoveOrderInfoByFleetID(fleet.ID) : (MoveOrderInfo)null;
			if (fleet.SystemID == 0 && (move == null || move.FromSystemID == 0 || move.ToSystemID == 0))
				distance = this.Distance(fleet);
			else if (move == null)
				distance = this.SeenLeg(fleet.SystemID, this._system);
			else
				distance = this.SeenLeg(move.FromSystemID, move.ToSystemID) * Math.Max(1f - move.Progress, 0.0f) + this.SeenLeg(move.ToSystemID, this._system);
			if ((double)this.Distance(fleet) > (double)this.Range(fleet))
				distance = Math.Max(distance, this.Range(fleet) + 0.01f);
			this._seenDistances.Add(fleet.ID, distance);
			return distance;
		}

		private float SeenLeg(int from, int to)
		{
			return GameSession.GetGravityWellTravelDistance(this._db, new MoveOrderInfo() { FromSystemID = from, ToSystemID = to }, this._seen);
		}

		private float Distance(FleetInfo fleet)
		{
			float distance;
			if (!this._distances.TryGetValue(fleet.ID, out distance))
			{
				distance = Kerberos.Sots.StarFleet.StarFleet.GetTripDistance(this._game, fleet, this._system);
				this._distances.Add(fleet.ID, distance);
			}
			return distance;
		}
	}
}
