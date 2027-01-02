// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.UI.OverlayMission
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.Data;
using Kerberos.Sots.Engine;
using Kerberos.Sots.Framework;
using Kerberos.Sots.GameStates;
using Kerberos.Sots.PlayerFramework;
using Kerberos.Sots.StarFleet;
using Kerberos.Sots.StarMapElements;
using Kerberos.Sots.Strategy;
using Kerberos.Sots.Strategy.InhabitedPlanet;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kerberos.Sots.UI
{
	internal abstract class OverlayMission : Dialog
	{
		private readonly string SystemButton = "systembtn";
		private readonly List<ShipItem> _vitals = new List<ShipItem>();
		private readonly List<ShipItem> _escorts = new List<ShipItem>();
		private readonly List<ShipItem> _additionalShips = new List<ShipItem>();
		// Ships added with the arrows in the fleet list: how many of each design, for each fleet.
		private readonly Dictionary<int, Dictionary<int, int>> _extraShips = new Dictionary<int, Dictionary<int, int>>();
		protected const string UIFleetList = "gameFleetList";
		protected const string UISystemList = "gameSystemList";
		protected const string UIRelocateFleetList = "gameRelocateFleet";
		protected const string UISystemMap = "partMiniSystem";
		protected const string UIAvailableFleetsList = "invalid";
		protected const string UIFleetVitalsList = "invalid";
		protected const string UIFleetEscortsList = "invalid";
		protected const string UISystemDetails = "systemDetailsWidget";
		protected const string UIMissionTimes = "gameMissionTimes";
		protected const string UIMissionAdmiralName = "gameAdmiralName";
		protected const string UIMissionAdmiralFleet = "gameAdmiralFleet";
		protected const string UIMissionAdmiralSkills = "gameAdmiralSkills";
		protected const string UIMissionAdmiralAvatar = "gameAdmiralAvatar";
		protected const string UIMissionTitle = "gameMissionTitle";
		protected const string UIConfirmMissionButton = "gameConfirmMissionButton";
		protected const string UIConfirmMissionAndContinueButton = "gameConfirmAndContinueMissionButton";
		protected const string UICancelMissionButton = "gameCancelMissionButton";
		protected const string UIMissionPlanetDetails = "gameMissionPlanet";
		protected const string UIMissionNotes = "gameMissionNotes";
		protected const string UIToggleRebase = "gameRebaseToggle";
		protected const string UIToggleRebaseStn = "gameRebaseToggleStn";
		protected const string UI2bbackground = "2B_Background";
		protected const string UI3bbackground = "3B_Background";
		protected const string UILYSlider = "LYSlider";
		protected const string UILYLabel = "right_label";
		protected const string UIAccelListBox = "AccelListBox";
		protected const string UIAccelList = "AccelList";
		protected const string UIPlaceAccelButton = "gamePlaceAccelerator";
		protected const int UIItemMissionTotalTime = 0;
		protected const int UIItemMissionTravelTime = 1;
		protected const int UIItemMissionTime = 2;
		protected const int UIItemMissionBuildTime = 3;
		protected const int UIItemMissionCostSeparator = 4;
		protected const int UIItemMissionCost = 5;
		protected const int UIItemMissionSupportTime = 6;
		protected App App;
		private IGameObject _selectedObject;
		protected int _selectedFleet;
		protected int _selectedPlanet;
		protected MissionEstimate _missionEstimate;
		private string _missionEstimateKey;
		protected FleetWidget _fleetWidget;
		private bool _canConfirm;
		public bool BlindEnter;
		protected bool _useDirectRoute;
		private string _zuulConfirm;
		private string _zuulBoreMissing;
		private string _zuulBoreRoute;
		private string _loaDirectRoute;
		private string _loaShearFleetConfirm;
		private string _loaFleetCompoSel;
		protected SystemWidget _systemWidget;
		private MissionType _missionType;
		private List<int> _ActiveSystems;
		protected bool _fleetCentric;
		protected bool _canExit;
		private int _TargetSystem;
		private int _rebasetarget;
		protected bool PathDrawEnabled;
		private bool _rebaseToggle;
		private bool _baseIsTarget; // The window filled in the new base, the player didn't pick it.
		protected StarMap _starMap;
		private StarMapState _starMapState;
		private StarMapViewFilter _lastFilter;
		private bool _shown;

		private string MissionScreen { get; set; }

		public int TargetSystem
		{
			get
			{
				return this._TargetSystem;
			}
			set
			{
				if (this._rebaseToggle)
				{
					this._baseIsTarget = value == this._TargetSystem;
					this.RebaseTarget = new int?(value);
					this.UpdateRebaseUI();
				}
				else
					this._TargetSystem = value;
			}
		}

		protected int? RebaseTarget
		{
			get
			{
				if (this._rebasetarget != 0)
					return new int?(this._rebasetarget);
				return new int?();
			}
			set
			{
				this._rebasetarget = value.Value;
			}
		}

		public bool CanConfirm
		{
			get
			{
				return this._canConfirm;
			}
		}

		public MissionType MissionType
		{
			get
			{
				return this._missionType;
			}
		}

		protected abstract bool CanConfirmMission();

		protected abstract void OnCommitMission();

		protected abstract void OnCanConfirmMissionChanged(bool newValue);

		protected abstract string GetMissionDetailsTitle();

		protected abstract void OnRefreshMissionDetails(MissionEstimate estimate);

		protected abstract IEnumerable<int> GetMissionTargetPlanets();

		protected bool IsValidFleetID(int fleetID)
		{
			return fleetID != 0 && !this.App.GameDatabase.GetFleetInfo(fleetID).IsReserveFleet;
		}

		protected bool ReBaseToggle
		{
			get
			{
				return this._rebaseToggle;
			}
			set
			{
				if (this._rebaseToggle == value)
					return;
				this.RebaseMode(value);
			}
		}

		public int SelectedPlanet
		{
			get
			{
				return this._selectedPlanet;
			}
			set
			{
				if (this._selectedPlanet == value)
					return;
				this._selectedPlanet = value;
				bool flag = false;
				this.App.GameDatabase.IsSurveyed(this.App.LocalPlayer.ID, this.SelectedSystem);
				if (this.SelectedPlanet != StarSystemDetailsUI.StarItemID)
				{
					PlanetInfo planetInfo = this.App.GameDatabase.GetPlanetInfo(this.SelectedPlanet);
					if (planetInfo != null && StellarBodyTypes.IsTerrestrial(planetInfo.Type.ToLowerInvariant()))
						flag = true;
				}
				this.App.UI.SetVisible("gameMissionPlanet", flag);
				this.RefreshMissionDetails(StationType.INVALID_TYPE, 1);
			}
		}

		private int SelectedSystem
		{
			get
			{
				StarMapSystem selectedObject = this._selectedObject as StarMapSystem;
				int num;
				if (selectedObject == null || !this.App.GetGameState<StarMapState>().StarMap.Systems.Forward.TryGetValue(selectedObject, out num))
					return 0;
				return num;
			}
		}

		public int SelectedFleet
		{
			get
			{
				return this._selectedFleet;
			}
			set
			{
				if (this._selectedFleet == value)
					return;
				bool choosingBase = this.ReBaseToggle;
				this._selectedFleet = value;
				this.RebuildShipLists(this.SelectedFleet);
				this.RefreshMissionDetails(this.GetSelectedStationtype(), 1);
				this.UpdateCanConfirmMission();
				this._starMapState.ClearStarmapFleetArrows();
				this._starMap.ClearSystemEffects();
				FleetInfo fleetInfo = this._app.GameDatabase.GetFleetInfo(this._selectedFleet);
				List<Vector3> path = new List<Vector3>();
				if (fleetInfo != null)
				{
					PlayerInfo playerInfo = this._app.GameDatabase.GetPlayerInfo(this.App.LocalPlayer.ID);
					StarSystemInfo starSystemInfo1 = this._app.GameDatabase.GetStarSystemInfo(fleetInfo.SystemID);
					Vector3? nullable = new Vector3?();
					if (this.MissionType == MissionType.INTERCEPT || this.MissionType == MissionType.SPECIAL_CONSTRUCT_STN)
					{
						int target = this.MissionType == MissionType.SPECIAL_CONSTRUCT_STN ? ((OverlaySpecialConstructionMission)this).TargetFleet : ((OverlayInterceptMission)this).TargetFleet;
						if (this._starMap.Fleets.Reverse.ContainsKey(target))
						{
							StarMapFleet starMapFleet = this._starMap.Fleets.Reverse.FirstOrDefault<KeyValuePair<int, StarMapFleet>>((Func<KeyValuePair<int, StarMapFleet>, bool>)(x => x.Key == target)).Value;
							if (starMapFleet != null)
								nullable = new Vector3?(starMapFleet.Position);
						}
					}
					else
					{
						StarSystemInfo starSystemInfo2 = this._app.GameDatabase.GetStarSystemInfo(this.TargetSystem);
						if (starSystemInfo2 != (StarSystemInfo)null && starSystemInfo1 != (StarSystemInfo)null)
						{
							this._starMap.SetMissionEffectTarget(starSystemInfo2, true);
							nullable = new Vector3?(starSystemInfo2.Origin);
							int tripTime;
							float tripDistance;
							foreach (int systemId in Kerberos.Sots.StarFleet.StarFleet.GetBestTravelPath(this.App.Game, fleetInfo.ID, starSystemInfo1.ID, starSystemInfo2.ID, out tripTime, out tripDistance, false, new float?(), new float?()))
								path.Add(this.App.GameDatabase.GetStarSystemOrigin(systemId));
						}
					}
					if (starSystemInfo1 != (StarSystemInfo)null && nullable.HasValue && this.PathDrawEnabled)
					{
						if (path.Count == 0)
							this._starMapState.AddMissionFleetArrow(starSystemInfo1.Origin, nullable.Value, playerInfo.PrimaryColor);
						else
							this._starMapState.AddMissionFleetArrow(path, playerInfo.PrimaryColor);
					}
				}
				if (this.ReBaseToggle)
					this.ReBaseToggle = false;
				this._baseIsTarget = false;
				this.RebaseTarget = new int?(0);
				this.UpdateRebaseUI();
				if (!choosingBase || value == 0)
					return;
				// The time and the Confirm button above were worked out while still choosing a base.
				this.RefreshMissionDetails(this.GetSelectedStationtype(), 1);
				this.UpdateCanConfirmMission();
			}
		}

		public static string GetAdmiralTraitText(AdmiralInfo.TraitType trait)
		{
			switch (trait)
			{
				case AdmiralInfo.TraitType.Thrifty:
					return App.Localize("@ADMIRALTRAITS_THRIFTY");
				case AdmiralInfo.TraitType.Wastrel:
					return App.Localize("@ADMIRALTRAITS_WASTREL");
				case AdmiralInfo.TraitType.Pathfinder:
					return App.Localize("@ADMIRALTRAITS_PATHFINDER");
				case AdmiralInfo.TraitType.Slippery:
					return App.Localize("@ADMIRALTRAITS_SLIPPERY");
				case AdmiralInfo.TraitType.Livingstone:
					return App.Localize("@ADMIRALTRAITS_LIVINGSTONE");
				case AdmiralInfo.TraitType.Conscript:
					return App.Localize("@ADMIRALTRAITS_CONSCRIPT");
				case AdmiralInfo.TraitType.TrueBeliever:
					return App.Localize("@ADMIRALTRAITS_TRUEBELIEVER");
				case AdmiralInfo.TraitType.GoodShepherd:
					return App.Localize("@ADMIRALTRAITS_GOODSHEPHERD");
				case AdmiralInfo.TraitType.BadShepherd:
					return App.Localize("@ADMIRALTRAITS_BADSHEPHERD");
				case AdmiralInfo.TraitType.GreenThumb:
					return App.Localize("@ADMIRALTRAITS_GREENTHUMB");
				case AdmiralInfo.TraitType.BlackThumb:
					return App.Localize("@ADMIRALTRAITS_BLACKTHUMB");
				case AdmiralInfo.TraitType.DrillSergeant:
					return App.Localize("@ADMIRALTRAITS_DRILLSERGEANT");
				case AdmiralInfo.TraitType.Vigilant:
					return App.Localize("@ADMIRALTRAITS_VIGILANT");
				case AdmiralInfo.TraitType.Architect:
					return App.Localize("@ADMIRALTRAITS_ARCHITECT");
				case AdmiralInfo.TraitType.Inquisitor:
					return App.Localize("@ADMIRALTRAITS_INQUISITOR");
				case AdmiralInfo.TraitType.Evangelist:
					return App.Localize("@ADMIRALTRAITS_EVANGELIST");
				case AdmiralInfo.TraitType.HeadHunter:
					return App.Localize("@ADMIRALTRAITS_HEADHUNTER");
				case AdmiralInfo.TraitType.TrueGrit:
					return App.Localize("@ADMIRALTRAITS_TRUEGRIT");
				case AdmiralInfo.TraitType.Hunter:
					return App.Localize("@ADMIRALTRAITS_HUNTER");
				case AdmiralInfo.TraitType.Defender:
					return App.Localize("@ADMIRALTRAITS_DEFENDER");
				case AdmiralInfo.TraitType.Attacker:
					return App.Localize("@ADMIRALTRAITS_ATTACKER");
				case AdmiralInfo.TraitType.ArtilleryExpert:
					return App.Localize("@ADMIRALTRAITS_ARTILLERYEXPERT");
				case AdmiralInfo.TraitType.Psion:
					return App.Localize("@ADMIRALTRAITS_PSION");
				case AdmiralInfo.TraitType.Skeptic:
					return App.Localize("@ADMIRALTRAITS_SKEPTIC");
				case AdmiralInfo.TraitType.MediaHero:
					return App.Localize("@ADMIRALTRAITS_MEDIAHERO");
				case AdmiralInfo.TraitType.GloryHound:
					return App.Localize("@ADMIRALTRAITS_GLORYHOUND");
				case AdmiralInfo.TraitType.Sherman:
					return App.Localize("@ADMIRALTRAITS_SHERMAN");
				case AdmiralInfo.TraitType.Technophobe:
					return App.Localize("@ADMIRALTRAITS_TECHNOPHOBE");
				case AdmiralInfo.TraitType.Elite:
					return App.Localize("@ADMIRALTRAITS_ELITE");
				default:
					throw new ArgumentOutOfRangeException(nameof(trait));
			}
		}

		public static string GetAdmiralTraitsString(App game, int admiralId)
		{
			string empty = string.Empty;
			foreach (AdmiralInfo.TraitType traitType in (AdmiralInfo.TraitType[])Enum.GetValues(typeof(AdmiralInfo.TraitType)))
			{
				if (game.GameDatabase.GetLevelForAdmiralTrait(admiralId, traitType) > 0)
				{
					if (!string.IsNullOrEmpty(empty))
						empty += ", ";
					empty += OverlayMission.GetAdmiralTraitText(traitType);
				}
			}
			return empty;
		}

		public void UpdateRebaseUI()
		{
			if (this.SelectedFleet != 0)
			{
				if (this.RebaseTarget.HasValue)
				{
					StarSystemInfo starSystemInfo = this.App.GameDatabase.GetStarSystemInfo(this.RebaseTarget.Value);
					this.App.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseTarget"), true);
					this.App.UI.SetText(this.UI.Path(this.ID, "gameRebaseTarget"), string.Format(App.Localize("@UI_FLEET_REBASE_DESC"), (object)starSystemInfo.Name));
					if (this._rebaseToggle)
						this.App.UI.SetText(this.UI.Path(this.ID, "gameEnterRebase"), App.Localize("@UI_DONE_REBASE"));
					else
						this.App.UI.SetText(this.UI.Path(this.ID, "gameEnterRebase"), App.Localize("@UI_REBASE_TARGET"));
				}
				else if (this._rebaseToggle)
				{
					this.App.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseTarget"), true);
					this.App.UI.SetText(this.UI.Path(this.ID, "gameRebaseTarget"), App.Localize("@UI_SELECT_REBASE_SYSTEM"));
					this.App.UI.SetText(this.UI.Path(this.ID, "gameEnterRebase"), App.Localize("@UI_DONE_REBASE"));
				}
				else
				{
					this.App.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseTarget"), false);
					this.App.UI.SetText(this.UI.Path(this.ID, "gameEnterRebase"), App.Localize("@UI_REBASE_TARGET"));
				}
			}
			else
			{
				this.App.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseTarget"), false);
				this.App.UI.SetText(this.UI.Path(this.ID, "gameEnterRebase"), App.Localize("@UI_REBASE_TARGET"));
			}
		}

		public void RebaseMode(bool mode)
		{
			if (mode)
			{
				this.CompileListOfRelocatableSystemsForFleet(this.SelectedFleet, true);
				this._starMap.SelectEnabled = true;
				this._starMap.FocusEnabled = true;
				if (this.MissionType == MissionType.COLONIZATION && this._starMap.Systems.Reverse.ContainsKey(this.TargetSystem)) // It can be the base once there's a colony.
				{
					this._starMap.Systems.Reverse[this.TargetSystem].SetIsEnabled(true);
					this._starMap.Systems.Reverse[this.TargetSystem].SetIsSelectable(true);
				}
				if (this.RebaseTarget.HasValue) // Chosen before. Keep it.
				{
					this._rebaseToggle = true;
					this.FocusOnStarSystem(this.RebaseTarget.Value);
				}
				else if (Kerberos.Sots.StarFleet.StarFleet.CanDoRelocationMissionToTarget(this._app.Game, this.TargetSystem, this.SelectedFleet) || this.MissionType == MissionType.COLONIZATION)
				{
					this._baseIsTarget = true;
					this.RebaseTarget = new int?(this.TargetSystem);
				}
			}
			else
			{
				this.SystemCentricSystemUIRefresh();
				if (this._starMap.Systems.Reverse.ContainsKey(this.TargetSystem))
				{
					this._starMap.Systems.Reverse[this.TargetSystem].SetIsSelectable(true); // The map won't go back to it otherwise.
					StarMapSystem starMapSystem = this._starMap.Systems.Reverse.FirstOrDefault<KeyValuePair<int, StarMapSystem>>((Func<KeyValuePair<int, StarMapSystem>, bool>)(x => x.Key == this.TargetSystem)).Value;
					this._starMap.Select((IGameObject)starMapSystem);
					this._starMap.SetFocus((IGameObject)starMapSystem);
				}
				this._starMap.SelectEnabled = this._fleetCentric;
				this._starMap.FocusEnabled = this._fleetCentric;
			}
			this._rebaseToggle = mode;
			this.UpdateRebaseUI();
		}

		public List<int> CompileListOfRelocatableSystemsForFleet(int fleetid, bool updatestarmap = true)
		{
			if (updatestarmap)
			{
				foreach (int key in this._starMap.Systems.Reverse.Keys)
				{
					this._starMap.Systems.Reverse[key].SetIsEnabled(false);
					this._starMap.Systems.Reverse[key].SetIsSelectable(false);
				}
			}
			List<StarSystemInfo> list = this.App.GameDatabase.GetStarSystemInfos().ToList<StarSystemInfo>();
			FleetInfo fleetInfo = this._app.GameDatabase.GetFleetInfo(fleetid);
			List<int> intList = new List<int>();
			foreach (int systemId in list.Select<StarSystemInfo, int>((Func<StarSystemInfo, int>)(x => x.ID)))
			{
				if (Kerberos.Sots.StarFleet.StarFleet.CanDoRelocationMissionToTarget(this._app.Game, systemId, fleetid))
					intList.Add(systemId);
			}
			if (!intList.Contains(fleetInfo.SupportingSystemID))
				intList.Add(fleetInfo.SupportingSystemID);
			if (updatestarmap)
			{
				foreach (int key in this._starMap.Systems.Reverse.Keys)
				{
					this._starMap.Systems.Reverse[key].SetIsEnabled(intList.Contains(key));
					this._starMap.Systems.Reverse[key].SetIsSelectable(intList.Contains(key));
				}
			}
			return intList;
		}

		public static void RefreshFleetAdmiralDetails(
		  App _app,
		  string ID,
		  int fleetId,
		  string Element = "admiralDetails")
		{
			FleetInfo fleetInfo = _app.GameDatabase.GetFleetInfo(fleetId);
			_app.GameDatabase.GetFactionName(_app.GameDatabase.GetFleetFaction(fleetId));
			string empty1 = string.Empty;
			string empty2 = string.Empty;
			if (fleetInfo.AdmiralID == 0)
				return;
			_app.UI.SetVisible(_app.UI.Path(ID, Element, "traitsLabel"), true);
			AdmiralInfo admiralInfo = _app.GameDatabase.GetAdmiralInfo(fleetInfo.AdmiralID);
			string name = admiralInfo.Name;
			OverlayMission.GetAdmiralTraitsString(_app, fleetInfo.AdmiralID);
			string race = admiralInfo.Race;
			string str = "Deep Space";
			if (admiralInfo.HomeworldID.HasValue)
			{
				OrbitalObjectInfo orbitalObjectInfo = _app.GameDatabase.GetOrbitalObjectInfo(admiralInfo.HomeworldID.Value);
				if (orbitalObjectInfo != null)
				{
					if (_app.GameDatabase.GetFleetInfoByAdmiralID(admiralInfo.ID, FleetType.FL_NORMAL) != null)
					{
						StarSystemInfo starSystemInfo = _app.GameDatabase.GetStarSystemInfo(fleetInfo.SystemID);
						if (starSystemInfo != (StarSystemInfo)null)
							str = starSystemInfo.Name;
					}
					else
						str = _app.GameDatabase.GetStarSystemInfo(orbitalObjectInfo.StarSystemID).Name;
				}
			}
			_app.UI.SetPropertyString(_app.UI.Path(ID, "admiralName"), "text", string.Format(App.Localize("@ADMIRAL_DIALOG_NAME_COLON"), (object)admiralInfo.Name));
			_app.UI.SetPropertyString(_app.UI.Path(ID, "admiralLocation"), "text", string.Format(App.Localize("@ADMIRAL_DIALOG_LOCATION_COLON"), (object)str));
			_app.UI.SetPropertyString(_app.UI.Path(ID, "admiralAge"), "text", string.Format(App.Localize("@ADMIRAL_DIALOG_AGE_COLON"), (object)((int)admiralInfo.Age).ToString()));
			string admiralAvatar = Kerberos.Sots.StarFleet.StarFleet.GetAdmiralAvatar(_app, admiralInfo.ID);
			_app.UI.SetPropertyString(_app.UI.Path(ID, "admiralImage"), "sprite", admiralAvatar);
			IEnumerable<AdmiralInfo.TraitType> admiralTraits = _app.GameDatabase.GetAdmiralTraits(admiralInfo.ID);
			_app.UI.ClearItems(_app.UI.Path(ID, "admiralTraits"));
			int userItemId = 0;
			foreach (AdmiralInfo.TraitType traitType in admiralTraits)
			{
				string admiralTraitText = OverlayMission.GetAdmiralTraitText(traitType);
				if (traitType != admiralTraits.Last<AdmiralInfo.TraitType>())
					admiralTraitText += ", ";
				_app.UI.AddItem(_app.UI.Path(ID, "admiralTraits"), "", userItemId, "");
				string itemGlobalId = _app.UI.GetItemGlobalID(_app.UI.Path(ID, "admiralTraits"), "", userItemId, "");
				++userItemId;
				_app.UI.SetPropertyString(itemGlobalId, "text", admiralTraitText);
				if (AdmiralInfo.IsGoodTrait(traitType))
					_app.UI.SetPropertyColorNormalized(itemGlobalId, "color", new Vector3(0.0f, 1f, 0.0f));
				else
					_app.UI.SetPropertyColorNormalized(itemGlobalId, "color", new Vector3(1f, 0.0f, 0.0f));
				_app.UI.SetTooltip(itemGlobalId, AdmiralInfo.GetTraitDescription(traitType, _app.GameDatabase.GetLevelForAdmiralTrait(admiralInfo.ID, traitType)));
			}
		}

		protected void RebuildShipLists(int fleetId)
		{
			FleetInfo fleetInfo = this.App.GameDatabase.GetFleetInfo(fleetId);
			if (fleetInfo == null)
				return;
			IEnumerable<ShipInfo> shipInfoByFleetId = this.App.GameDatabase.GetShipInfoByFleetID(fleetInfo.ID, false);
			List<int> missionCapableShips = Kerberos.Sots.StarFleet.StarFleet.GetMissionCapableShips(this.App.Game, fleetInfo.ID, this._missionType);
			this._vitals.Clear();
			this._escorts.Clear();
			List<int> intList = (List<int>)null;
			if (missionCapableShips.Count == 0)
				intList = DesignLab.GetMissionRequiredDesigns(this.App.Game, this._missionType, this.App.LocalPlayer.ID);
			if (intList != null)
			{
				foreach (int designID in intList)
				{
					ShipItem shipItem = new ShipItem(new ShipInfo()
					{
						DesignID = designID,
						DesignInfo = this.App.GameDatabase.GetDesignInfo(designID)
					});
					++shipItem.NumAdded;
					this._vitals.Add(shipItem);
				}
			}
			foreach (ShipInfo shipInfo in shipInfoByFleetId)
			{
				if (missionCapableShips.Contains(shipInfo.ID))
					this._vitals.Add(new ShipItem(shipInfo));
				else
					this._escorts.Add(new ShipItem(shipInfo));
			}
		}

		protected void SyncShipListEscorts()
		{
			this.App.UI.ClearItems("invalid");
			foreach (ShipItem escort in this._escorts)
				this.App.UI.AddItem("invalid", "name", escort.ShipID, escort.Name);
		}

		// One line of the lists at the top right of a mission screen.
		protected sealed class MissionRow
		{
			public string Label;
			public string Value;
			public string Hint;
			public bool Dim;

			public MissionRow(string label, string value, string hint, bool dim = false)
			{
				this.Label = App.Localize(label);
				this.Value = value;
				this.Hint = App.Localize(hint);
				this.Dim = dim;
			}

			// None for a real 0.
			public static MissionRow Turns(string label, int turns, string hint)
			{
				if (turns <= 0)
					return new MissionRow(label, App.Localize("@UI_MISSIONLIST_NONE"), hint, true);
				return new MissionRow(label, MissionRow.TurnText(turns, string.Empty), hint);
			}

			// A dash for a number the game can't work out.
			public static MissionRow Unknown(string label, string hint)
			{
				return new MissionRow(label, "-", hint, true);
			}

			public static MissionRow Credits(string label, float credits, string hint)
			{
				return new MissionRow(label, credits.ToString("N0") + " " + App.Localize("@UI_MISSIONLIST_CREDITS"), hint);
			}

			public static string TurnText(int turns, string suffix)
			{
				return turns.ToString("N0") + suffix + " " + App.Localize(turns == 1 && suffix.Length == 0 ? "@UI_MISSIONLIST_TURN" : "@UI_MISSIONLIST_TURNS");
			}
		}

		private const int MissionListCount = 3;
		private const int MissionListRowCount = 2;
		private static readonly string[] MissionListSets = new string[2] { "missionList", "missionListCompact" };

		protected static MissionRow TravelRow(MissionEstimate estimate)
		{
			return MissionRow.Turns("@UI_MISSIONLIST_TRAVEL", estimate.TotalTravelTurns, estimate.TurnsToReturn > 0 ? "@UI_MISSIONLIST_HINT_TRAVEL" : "@SURVEYMISSION_HINT");
		}

		// Fills the lists: the mission itself, then whatever this kind of mission adds, then the ships it still needs.
		protected void ShowMissionLists(MissionEstimate estimate, string heading = null, params MissionRow[] rows)
		{
			this.ShowMissionLists(estimate, OverlayMission.TravelRow(estimate), heading, rows);
		}

		protected void ShowMissionLists(MissionEstimate estimate, MissionRow travel, string heading, params MissionRow[] rows)
		{
			List<KeyValuePair<string, MissionRow[]>> lists = new List<KeyValuePair<string, MissionRow[]>>();
			// The support trips are part of the total, so without them the total is only a minimum.
			bool minimum = estimate.TripsTillSelfSufficeincy < 0 || estimate.NeedsMoreTrips;
			lists.Add(new KeyValuePair<string, MissionRow[]>("@UI_MISSIONLIST_MISSION", new MissionRow[2]
			{
				new MissionRow("@UI_MISSIONLIST_TOTAL", MissionRow.TurnText(estimate.TotalTurns, minimum ? "+" : string.Empty), estimate.NeedsMoreTrips ? "@UI_MISSIONLIST_HINT_MANY_TRIPS" : minimum ? "@UI_MISSIONLIST_HINT_MINIMUM" : "@UI_MISSIONLIST_HINT_TOTAL"),
				travel
			}));
			if (rows.Length > 0)
				lists.Add(new KeyValuePair<string, MissionRow[]>(heading, rows));
			float shipCost = estimate.ConstructionCost - estimate.StationCost;
			if (estimate.TurnsForConstruction > 0 || (double)shipCost > 0.0)
				lists.Add(this.NewShipsList(estimate.TurnsForConstruction, shipCost));
			this.PlaceMissionLists(lists);
		}

		private KeyValuePair<string, MissionRow[]> NewShipsList(int turns, float cost)
		{
			MissionRow build = !this.HasRoomForExtraShips()
				? MissionRow.Unknown("@UI_MISSIONLIST_BUILD", "@UI_MISSIONLIST_HINT_NO_ROOM")
				: turns > 0
					? MissionRow.Turns("@UI_MISSIONLIST_BUILD", turns, "@UI_MISSIONLIST_HINT_BUILD")
					: MissionRow.Unknown("@UI_MISSIONLIST_BUILD", "@UI_MISSIONLIST_HINT_NO_BUILD");
			return new KeyValuePair<string, MissionRow[]>("@UI_MISSIONLIST_NEW_SHIPS", new MissionRow[2]
			{
				build,
				MissionRow.Credits("@UI_MISSIONLIST_COST", cost, "@UI_MISSIONLIST_HINT_SHIP_COST")
			});
		}

		// These missions follow a moving fleet, so there is no system to work out a travel time to.
		private bool ChasesFleet
		{
			get
			{
				return this.MissionType == MissionType.INTERCEPT || this.MissionType == MissionType.SPECIAL_CONSTRUCT_STN;
			}
		}

		private void ShowMovingTargetLists()
		{
			List<KeyValuePair<string, MissionRow[]>> lists = new List<KeyValuePair<string, MissionRow[]>>()
			{
				new KeyValuePair<string, MissionRow[]>("@UI_MISSIONLIST_MISSION", new MissionRow[2]
				{
					MissionRow.Unknown("@UI_MISSIONLIST_TOTAL", "@UI_MISSIONLIST_HINT_MOVING"),
					MissionRow.Unknown("@UI_MISSIONLIST_TRAVEL", "@UI_MISSIONLIST_HINT_MOVING")
				})
			};
			List<int> designs = this.GetDesignsToBuild();
			if (designs.Count > 0)
			{
				double cost;
				int turns = Kerberos.Sots.StarFleet.StarFleet.GetTurnsToBuild(this.App.Game, this.App.GameDatabase.GetFleetInfo(this.SelectedFleet), designs, out cost);
				lists.Add(this.NewShipsList(turns, (float)cost));
			}
			this.PlaceMissionLists(lists);
		}

		private void PlaceMissionLists(List<KeyValuePair<string, MissionRow[]>> lists)
		{
			// Slot 0 is the one against the right edge, so the lists are placed from the last one back.
			for (int slot = 0; slot < OverlayMission.MissionListCount; ++slot)
			{
				// The layout shows one of the two sets, depending on how wide the screen is.
				foreach (string set in OverlayMission.MissionListSets)
				{
					string list = this.App.UI.Path(this.ID, set + (object)slot);
					bool used = slot < lists.Count;
					this.App.UI.SetVisible(list, used);
					if (!used)
						continue;
					KeyValuePair<string, MissionRow[]> content = lists[lists.Count - 1 - slot];
					this.App.UI.SetText(this.App.UI.Path(list, "missionListHeading"), App.Localize(content.Key));
					for (int index = 0; index < OverlayMission.MissionListRowCount; ++index)
						this.ShowMissionRow(this.App.UI.Path(list, "missionRow" + (object)index), index < content.Value.Length ? content.Value[index] : null);
				}
			}
		}

		protected void ShowStationLists(MissionEstimate estimate, string timeLabel, string timeHint)
		{
			MissionRow time = estimate.TurnsAtTarget > 0
				? MissionRow.Turns(timeLabel, estimate.TurnsAtTarget, timeHint)
				: MissionRow.Unknown(timeLabel, timeHint);
			if ((double)estimate.StationCost > 0.0)
				this.ShowMissionLists(estimate, "@UI_MISSIONLIST_STATION", time, MissionRow.Credits("@UI_MISSIONLIST_COST", estimate.StationCost, "@UI_MISSIONLIST_HINT_STATION_COST"));
			else
				this.ShowMissionLists(estimate, "@UI_MISSIONLIST_STATION", time);
		}

		private void ShowMissionRow(string panel, MissionRow row)
		{
			this.App.UI.SetVisible(panel, row != null);
			if (row == null)
				return;
			this.App.UI.SetText(this.App.UI.Path(panel, "missionRowLabel"), row.Label);
			string value = this.App.UI.Path(panel, "missionRowValue");
			this.App.UI.SetText(value, row.Value);
			if (row.Dim)
				this.App.UI.SetPropertyColor(value, "color", 122f, 116f, 104f);
			else
				this.App.UI.SetPropertyColor(value, "color", 236f, 236f, 232f);
			this.App.UI.SetTooltip(this.App.UI.Path(panel, "missionRowHover"), row.Hint);
		}

		private void HideMissionLists()
		{
			for (int slot = 0; slot < OverlayMission.MissionListCount; ++slot)
			{
				foreach (string set in OverlayMission.MissionListSets)
					this.App.UI.SetVisible(this.App.UI.Path(this.ID, set + (object)slot), false);
			}
		}

		// Added to the end of the title, for example " - Arrives in 2 turns".
		protected static string GetArrivalText(int turns)
		{
			if (turns <= 0)
				return string.Empty;
			return " " + string.Format(App.Localize(turns == 1 ? "@UI_MISSION_ARRIVES_TURN" : "@UI_MISSION_ARRIVES_TURNS"), (object)turns);
		}

		// The rows below are only used by the station placement screen, which keeps its own small list.
		public static void AddCommonMissionTimes(App game, MissionEstimate estimate)
		{
			OverlayMission.AddMissionTime(game, 0, App.Localize("@MISSIONWIDGET_TOTAL_MISSION_TIME"), estimate.TotalTurns, string.Empty);
			if (estimate.TurnsForConstruction > 0)
				OverlayMission.AddMissionTime(game, 3, App.Localize("@MISSIONWIDGET_BUILD_TIME"), estimate.TurnsForConstruction, string.Empty);
			if (estimate.TotalTravelTurns <= 0)
				return;
			string hint = App.Localize("@SURVEYMISSION_HINT");
			OverlayMission.AddMissionTime(game, 1, App.Localize("@MISSIONWIDGET_TRAVEL_TIME"), estimate.TotalTravelTurns, hint);
		}

		public static void AddMissionEstimate(
		  App game,
		  int itemId,
		  string label,
		  string value,
		  string units,
		  string incButtonId,
		  string decButtonId,
		  string hint)
		{
			game.UI.AddItem("gameMissionTimes", string.Empty, itemId, string.Empty);
			game.UI.SetItemPropertyString("gameMissionTimes", string.Empty, itemId, nameof(label), "text", label);
			game.UI.SetItemPropertyString("gameMissionTimes", string.Empty, itemId, nameof(value), "text", value);
			game.UI.SetItemPropertyString("gameMissionTimes", string.Empty, itemId, nameof(units), "text", units);
			if (!string.IsNullOrEmpty(hint))
			{
				game.UI.SetItemPropertyString("gameMissionTimes", string.Empty, itemId, nameof(hint), "text", hint);
				game.UI.SetVisible(game.UI.Path(game.UI.GetItemGlobalID("gameMissionTimes", string.Empty, itemId, string.Empty), nameof(hint)), true);
			}
			else
				game.UI.SetVisible(game.UI.Path(game.UI.GetItemGlobalID("gameMissionTimes", string.Empty, itemId, string.Empty), nameof(hint)), false);
		}

		public static void AddMissionTime(
		  App game,
		  int itemId,
		  string label,
		  int numTurns,
		  string hint)
		{
			string str = string.Format("{0}", (object)numTurns);
			string units = numTurns == 1 ? App.Localize("@TURN") : App.Localize("@TURNS");
			OverlayMission.AddMissionEstimate(game, itemId, label, str, units, string.Empty, string.Empty, hint);
		}

		public static void AddMissionCost(App game, MissionEstimate estimate)
		{
			string str = string.Format("{0}", (object)estimate.ConstructionCost.ToString("N0"));
			OverlayMission.AddMissionEstimate(game, 4, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
			OverlayMission.AddMissionEstimate(game, 5, App.Localize("@MISSIONWIDGET_COST"), str, App.Localize("@MISSIONWIDGET_CREDITS"), string.Empty, string.Empty, string.Empty);
		}

		protected List<int> GetDesignsToBuild()
		{
			List<int> designs = new List<int>();
			this._vitals.ForEach((Action<ShipItem>)(x => designs.AddRange(Enumerable.Repeat<int>(x.DesignID, x.NumAdded))));
			this._escorts.ForEach((Action<ShipItem>)(x => designs.AddRange(Enumerable.Repeat<int>(x.DesignID, x.NumAdded))));
			this._additionalShips.ForEach((Action<ShipItem>)(x => designs.AddRange(Enumerable.Repeat<int>(x.DesignID, x.NumAdded))));
			Dictionary<int, int> extraShips;
			if (this._extraShips.TryGetValue(this.SelectedFleet, out extraShips))
			{
				foreach (KeyValuePair<int, int> extra in extraShips)
					designs.AddRange(Enumerable.Repeat<int>(extra.Key, extra.Value));
			}
			return designs;
		}

		private bool HasExtraShips()
		{
			Dictionary<int, int> extraShips;
			return this._extraShips.TryGetValue(this.SelectedFleet, out extraShips) && extraShips.Values.Any<int>((Func<int, bool>)(x => x > 0));
		}

		private bool HasRoomForExtraShips()
		{
			if (!this.HasExtraShips())
				return true;
			int points = this.App.GameDatabase.GetFleetCommandPointCost(this.SelectedFleet);
			foreach (int designID in this.GetDesignsToBuild())
				points += this.App.GameDatabase.GetCommandPointCost(designID);
			return points <= this.App.GameDatabase.GetFleetCommandPointQuota(this.SelectedFleet);
		}

		// A fleet waits for its new ships, so one that can't get them would never leave.
		private bool CanBuildExtraShips()
		{
			if (!this.HasExtraShips())
				return true;
			double cost;
			FleetInfo fleet = this.App.GameDatabase.GetFleetInfo(this.SelectedFleet);
			return fleet != null && this.HasRoomForExtraShips() && Kerberos.Sots.StarFleet.StarFleet.GetTurnsToBuild(this.App.Game, fleet, this.GetDesignsToBuild(), out cost) > 0;
		}

		// The planet the time estimate is for. Screens with their own planet list keep the choice in their own field.
		protected virtual int EstimatePlanet
		{
			get
			{
				return this.SelectedPlanet;
			}
		}

		// Everything a colony estimate depends on, or null for the missions that are quick to work out.
		private string GetEstimateKey(List<int> designs)
		{
			if (this._missionType != MissionType.COLONIZATION)
				return null;
			FleetInfo fleet = this.App.GameDatabase.GetFleetInfo(this.SelectedFleet);
			if (fleet == null)
				return null;
			return string.Join("|", new string[]
			{
				this.App.GameDatabase.GetTurnCount().ToString(),
				fleet.ID.ToString(),
				fleet.SupportingSystemID.ToString(),
				string.Join(",", this.App.GameDatabase.GetShipInfoByFleetID(fleet.ID, false).Select<ShipInfo, string>((Func<ShipInfo, string>)(x => x.ID.ToString()))),
				this.TargetSystem.ToString(),
				this.EstimatePlanet.ToString(),
				string.Join(",", designs.Select<int, string>((Func<int, string>)(x => x.ToString()))),
				this.ReBaseToggle.ToString()
			});
		}

		protected virtual void RefreshMissionDetails(StationType type = StationType.INVALID_TYPE, int stationLevel = 1)
		{
			if (this.ChasesFleet)
			{
				if (this.SelectedFleet != 0)
				{
					OverlayMission.RefreshFleetAdmiralDetails(this.App, this.ID, this.SelectedFleet, "admiralDetails");
					this.ShowMovingTargetLists();
				}
				else
					this.HideMissionLists();
				this.App.UI.SetText(this.App.UI.Path(this.ID, "gameMissionTitle"), this.GetMissionDetailsTitle());
				return;
			}
			if (this.TargetSystem == 0)
				return;
			// Most callers don't know which station is picked, and without it the time and cost come out as 0.
			if (type == StationType.INVALID_TYPE)
				type = this.GetSelectedStationtype();
			string missionDetailsTitle = this.GetMissionDetailsTitle();
			if (this.SelectedFleet != 0)
			{
				if (this.MissionType != MissionType.REACTION)
					OverlayMission.RefreshFleetAdmiralDetails(this.App, this.ID, this.SelectedFleet, "admiralDetails");
				List<int> designs = this.GetDesignsToBuild();
				// Picking a fleet refreshes this three times over, and a colony forecast can simulate hundreds of turns.
				string key = this.GetEstimateKey(designs);
				if (key == null || key != this._missionEstimateKey || this._missionEstimate == null)
				{
					System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
					this._missionEstimate = Kerberos.Sots.StarFleet.StarFleet.GetMissionEstimate(this.App.Game, this._missionType, type, this.SelectedFleet, this.TargetSystem, this.EstimatePlanet, designs, stationLevel, this.ReBaseToggle, new float?(), new float?());
					this._missionEstimateKey = key;
					if (timer.ElapsedMilliseconds >= 50L)
						App.Log.Trace(string.Format("{0} estimate took {1} ms", (object)this._missionType, (object)timer.ElapsedMilliseconds), "game");
				}
				missionDetailsTitle += OverlayMission.GetArrivalText(this._missionEstimate.TurnsToArrival);
				this.OnRefreshMissionDetails(this._missionEstimate);
			}
			else
				this.HideMissionLists();
			this.App.UI.SetText(this.App.UI.Path(this.ID, "gameMissionTitle"), missionDetailsTitle);
		}

		private void RefreshConstructionCount()
		{
			IEnumerable<FleetInfo> fleetInfos = this.CollectAvailableFleets(this._missionType, this.TargetSystem);
			this.App.GameDatabase.GetStarSystemInfo(this.TargetSystem);
			foreach (FleetInfo fleetInfo in fleetInfos)
			{
				string str = string.Format("FleetItem{0}", (object)fleetInfo.ID);
				IEnumerable<ShipInfo> shipInfoByFleetId = this.App.GameDatabase.GetShipInfoByFleetID(fleetInfo.ID, false);
				string listId = this.App.UI.Path("invalid", str, "invalid");
				foreach (ShipItem vital in this._vitals)
				{
					ShipItem item = vital;
					int num = shipInfoByFleetId.Count<ShipInfo>((Func<ShipInfo, bool>)(x => x.DesignID == item.DesignID));
					this.App.UI.SetItemPropertyString(listId, "count", item.ShipID, string.Empty, "text", string.Concat((object)(num + item.NumAdded)));
				}
			}
		}

		public OverlayMission(
		  App game,
		  StarMapState state,
		  StarMap starmap,
		  MissionType missionType,
		  string template = "OverlaySurveyMission")
		  : base(game, template)
		{
			this._starMapState = state;
			this._starMap = starmap;
			this._starMapState.OnObjectSelectionChanged += new StarMapState.ObjectSelectionChangedDelegate(this.OnStarmapSelectedObjectChanged);
			this.App = game;
			this._missionType = missionType;
		}

		public void Show(int system)
		{
			if (this.ID != "")
				this.App.UI.DestroyPanel(this.ID);
			this.SetID(Guid.NewGuid().ToString());
			this.App.UI.CreateOverlay((Dialog)this, null);
			this._fleetCentric = false;
			this.TargetSystem = system;
			this.App.UI.ShowOverlay((Dialog)this);
		}

		public void ShowFleetCentric(int fleetid)
		{
			if (this.ID != "")
				this.App.UI.DestroyPanel(this.ID);
			this.SetID(Guid.NewGuid().ToString());
			this.App.UI.CreateOverlay((Dialog)this, null);
			this._fleetCentric = true;
			this.TargetSystem = 0;
			this.SelectedFleet = fleetid;
			this.App.UI.ShowOverlay((Dialog)this);
		}

		public bool GetShown()
		{
			return this._shown;
		}

		public void Hide()
		{
			if (!this._canExit)
				return;
			this.App.UI.Send((object)"SetWidthProp", (object)"OH_StarMap", (object)"parent:width");
			this.App.GetGameState<StarMapState>().ShowInterface = true;
			this.App.GetGameState<StarMapState>().RightClickEnabled = true;
			this.App.GetGameState<StarMapState>().RefreshStarmap(StarMapState.StarMapRefreshType.REFRESH_NORMAL);
			this.OnExit();
			this._shown = false;
			this.App.UI.CloseDialog((Dialog)this, false);
		}

		public override void Initialize()
		{
			this._fleetWidget = new FleetWidget(this.App, this.App.UI.Path(this.ID, "gameFleetList"));
			this._systemWidget = new SystemWidget(this.App, this.App.UI.Path(this.ID, "starDetailsCard"));
		}

		protected virtual void OnEnter()
		{
			this._canConfirm = false;
			this._useDirectRoute = false;
			this._canExit = true;
			this._extraShips.Clear();
			this.ReBaseToggle = false;
			if (!this._fleetCentric)
				this.SelectedFleet = 0;
			this.PathDrawEnabled = true;
			if (this.MissionType == MissionType.SURVEY || this.MissionType == MissionType.INTERCEPT || (this.MissionType == MissionType.PIRACY || this.MissionType == MissionType.DEPLOY_NPG) || this._fleetCentric)
			{
				this.App.UI.SetVisible(this.UI.Path(this.ID, "gameConfirmAndContinueMissionButton"), false);
				this.App.UI.SetVisible(this.UI.Path(this.ID, "2B_Background"), true);
				this.App.UI.SetVisible(this.UI.Path(this.ID, "3B_Background"), false);
			}
			else
			{
				this.App.UI.SetVisible(this.UI.Path(this.ID, "gameConfirmAndContinueMissionButton"), true);
				this.App.UI.SetVisible(this.UI.Path(this.ID, "2B_Background"), false);
				this.App.UI.SetVisible(this.UI.Path(this.ID, "3B_Background"), true);
			}
			this.App.UI.SetVisible(this.UI.Path(this.ID, "LYSlider"), (this.MissionType == MissionType.DEPLOY_NPG ? 1 : 0) != 0);
			if (this.MissionType == MissionType.INTERCEPT)
			{
				int target = ((OverlayInterceptMission)this).TargetFleet;
				if (this._starMap.Fleets.Reverse.ContainsKey(target))
					this._starMap.Select((IGameObject)this._starMap.Fleets.Reverse.FirstOrDefault<KeyValuePair<int, StarMapFleet>>((Func<KeyValuePair<int, StarMapFleet>, bool>)(x => x.Key == target)).Value);
			}
			else
			{
				if (this._fleetCentric && this.TargetSystem == 0)
					this.TargetSystem = this._app.GameDatabase.GetFleetInfo(this.SelectedFleet).SystemID;
				if (this._starMap.Systems.Reverse.ContainsKey(this.TargetSystem))
					this._starMap.Select((IGameObject)this._starMap.Systems.Reverse.FirstOrDefault<KeyValuePair<int, StarMapSystem>>((Func<KeyValuePair<int, StarMapSystem>, bool>)(x => x.Key == this.TargetSystem)).Value);
			}
			this._starMap.SelectEnabled = this._fleetCentric;
			this._starMap.FocusEnabled = this._fleetCentric;
			this.App.UI.GameEvent += new UIEventGameEvent(this.UICommChannel_GameEvent);
			this._fleetWidget.MissionMode = this._missionType;
			this._fleetWidget.EnemySelectionEnabled = false;
			List<FleetInfo> list = Kerberos.Sots.StarFleet.StarFleet.CollectAvailableFleets(this.App.Game, this.App.LocalPlayer.ID, this.TargetSystem, this._missionType, true).ToList<FleetInfo>();
			this._fleetWidget.SetSyncedFleets(list);
			this.ShowFleetsThatCantGo(list);
			List<int> intList1 = new List<int>();
			List<int> intList2 = new List<int>();
			intList1.Add(this.TargetSystem);
			foreach (FleetInfo fleetInfo in list)
			{
				if (!intList1.Contains(fleetInfo.SystemID))
					intList1.Add(fleetInfo.SystemID);
			}
			if (this._fleetCentric)
			{
				foreach (int num in Kerberos.Sots.StarFleet.StarFleet.CollectAvailableSystemsForFleetMission(this.App.Game.GameDatabase, this.App.Game, this.SelectedFleet, this._fleetWidget.MissionMode, false))
				{
					if (!intList1.Contains(num))
						intList1.Add(num);
					if (!intList2.Contains(num))
						intList2.Add(num);
				}
				if (intList2.Any<int>())
				{
					this.TargetSystem = intList2.First<int>();
					this.FocusOnStarSystem(this.TargetSystem);
				}
				if (this._systemWidget != null)
					this._systemWidget.Sync(this.TargetSystem);
				this._fleetWidget.SetSyncedFleets(this.SelectedFleet);
				this._fleetWidget.SelectedFleet = this.SelectedFleet;
			}
			foreach (int key in this._starMap.Systems.Reverse.Keys)
			{
				this._starMap.Systems.Reverse[key].SetIsEnabled(intList1.Contains(key));
				this._starMap.Systems.Reverse[key].SetIsSelectable(intList2.Contains(key));
			}
			foreach (int key in this._starMap.Fleets.Reverse.Keys)
				this._starMap.Fleets.Reverse[key].SetIsSelectable(false);
			this._app.UI.SetVisible(this.UI.Path(this.ID, "fleetMission"), (this._fleetCentric ? 1 : 0) != 0);
			this._app.UI.SetVisible(this.UI.Path(this.ID, "systemMission"), (!this._fleetCentric ? 1 : 0) != 0);
			this._app.UI.SetVisible(this.UI.Path(this.ID, "gameFleetList"), (!this._fleetCentric ? 1 : 0) != 0);
			this.BuildSystemList(intList2);
			this.UIListSelectSystem(this.TargetSystem);
			this._lastFilter = this._starMap.ViewFilter;
			this._starMap.ViewFilter = StarMapViewFilter.VF_MISSION;
			this._starMapState.ClearStarmapFleetArrows();
			this._starMap.ClearSystemEffects();
			this.UpdateCanConfirmMission();
			this.UpdateRebaseUI();
		}

		private void BuildSystemList(List<int> selectablesystems)
		{
			foreach (int selectablesystem in selectablesystems)
			{
				StarSystemInfo starSystemInfo = this._app.GameDatabase.GetStarSystemInfo(selectablesystem);
				this.App.UI.AddItem(this.App.UI.Path(this.ID, "gameSystemList"), "", selectablesystem, "A sys", "TinySystemCard_Button");
				string itemGlobalId = this._app.UI.GetItemGlobalID(this.App.UI.Path(this.ID, "gameSystemList"), "", starSystemInfo.ID, "");
				this._app.UI.SetPropertyString(this._app.UI.Path(itemGlobalId, this.SystemButton), "id", this.SystemButton + "|" + (object)starSystemInfo.ID);
				this._app.UI.GetGlobalID(this._app.UI.Path(itemGlobalId, "unselected"));
				this._app.UI.GetGlobalID(this._app.UI.Path(itemGlobalId, "selected"));
				this._app.UI.GetGlobalID(this._app.UI.Path(itemGlobalId, "contentselected"));
				this._app.UI.SetText(this._app.UI.Path(itemGlobalId, "itemName"), starSystemInfo.Name);
				Vector4 vector4 = StarHelper.CalcModelColor(new StellarClass(starSystemInfo.StellarClass));
				this._app.UI.SetPropertyColor(this._app.UI.Path(itemGlobalId, "colorGradient"), "color", new Vector3(vector4.X, vector4.Y, vector4.Z) * (float)byte.MaxValue);
			}
			this._ActiveSystems = selectablesystems;
		}

		private void UIListSelectSystem(int selectedsystem)
		{
			foreach (int activeSystem in this._ActiveSystems)
			{
				string itemGlobalId = this._app.UI.GetItemGlobalID(this.App.UI.Path(this.ID, "gameSystemList"), "", this._app.GameDatabase.GetStarSystemInfo(activeSystem).ID, "");
				string globalId1 = this._app.UI.GetGlobalID(this._app.UI.Path(itemGlobalId, "unselected"));
				string globalId2 = this._app.UI.GetGlobalID(this._app.UI.Path(itemGlobalId, "selected"));
				this._app.UI.GetGlobalID(this._app.UI.Path(itemGlobalId, "contentselected"));
				this._app.UI.SetVisible(globalId1, activeSystem != selectedsystem);
				this._app.UI.SetVisible(globalId2, activeSystem == selectedsystem);
			}
		}

		public void FocusOnStarSystem(int TargetSystem)
		{
			if (!this._starMap.Systems.Reverse.ContainsKey(TargetSystem))
				return;
			this._starMap.Select((IGameObject)this._starMap.Systems.Reverse.FirstOrDefault<KeyValuePair<int, StarMapSystem>>((Func<KeyValuePair<int, StarMapSystem>, bool>)(x => x.Key == TargetSystem)).Value);
		}

		protected virtual void SystemCentricSystemUIRefresh()
		{
			foreach (int key in this._starMap.Systems.Reverse.Keys)
			{
				this._starMap.Systems.Reverse[key].SetIsEnabled(false);
				this._starMap.Systems.Reverse[key].SetIsSelectable(false);
			}
			List<FleetInfo> list = Kerberos.Sots.StarFleet.StarFleet.CollectAvailableFleets(this.App.Game, this.App.LocalPlayer.ID, this.TargetSystem, this._missionType, true).ToList<FleetInfo>();
			List<int> intList = new List<int>();
			intList.Add(this.TargetSystem);
			foreach (FleetInfo fleetInfo in list)
			{
				if (!intList.Contains(fleetInfo.SystemID))
					intList.Add(fleetInfo.SystemID);
			}
			if (this._fleetCentric) // The mission can still go to any system on the list.
			{
				intList.AddRange((IEnumerable<int>)this._ActiveSystems);
				foreach (int key in this._starMap.Systems.Reverse.Keys)
					this._starMap.Systems.Reverse[key].SetIsSelectable(this._ActiveSystems.Contains(key));
			}
			foreach (int key in this._starMap.Systems.Reverse.Keys)
				this._starMap.Systems.Reverse[key].SetIsEnabled(intList.Contains(key));
		}

		protected virtual void OnExit()
		{
			foreach (int key in this._starMap.Systems.Reverse.Keys)
			{
				this._starMap.Systems.Reverse[key].SetIsEnabled(true);
				this._starMap.Systems.Reverse[key].SetIsSelectable(true);
			}
			foreach (int key in this._starMap.Fleets.Reverse.Keys)
				this._starMap.Fleets.Reverse[key].SetIsSelectable(true);
			this._starMap.ViewFilter = this._lastFilter;
			this._starMapState._lastFilterSelection = this._lastFilter;
			this._selectedObject = (IGameObject)null;
			this.SelectedFleet = 0;
			this.SelectedPlanet = 0;
			this.TargetSystem = 0;
			this._fleetWidget.SelectedFleet = 0;
			this._starMap.SelectEnabled = true;
			this._starMap.FocusEnabled = true;
			this._starMapState.RefreshMission();
		}

		protected virtual StationType GetSelectedStationtype()
		{
			return StationType.INVALID_TYPE;
		}

		protected bool CheckZuulHasBore()
		{
			FleetInfo fleetInfo = this.App.GameDatabase.GetFleetInfo(this._selectedFleet);
			if (!GameSession.FleetHasBore(this.App.GameDatabase, this._selectedFleet))
				return Kerberos.Sots.StarFleet.StarFleet.GetNodeTravelPath(this.App.GameDatabase, fleetInfo.SystemID, this.TargetSystem, fleetInfo.PlayerID, false, true, false).Count<int>() == 0;
			return false;
		}

		protected bool CheckZuulDirectRoute()
		{
			FleetInfo fleetInfo = this.App.GameDatabase.GetFleetInfo(this._selectedFleet);
			int tripTime1 = 0;
			int tripTime2 = 0;
			float tripDistance1 = 0.0f;
			float tripDistance2 = 0.0f;
			Kerberos.Sots.StarFleet.StarFleet.GetBestTravelPath(this.App.Game, this._selectedFleet, fleetInfo.SystemID, this.TargetSystem, out tripTime1, out tripDistance1, true, new float?(), new float?());
			Kerberos.Sots.StarFleet.StarFleet.GetBestTravelPath(this.App.Game, this._selectedFleet, fleetInfo.SystemID, this.TargetSystem, out tripTime2, out tripDistance2, false, new float?(), new float?());
			return (double)tripDistance1 != (double)tripDistance2;
		}

		protected bool CheckZuulNodeHealth()
		{
			StarSystemInfo starSystemInfo = this._app.GameDatabase.GetStarSystemInfo(this.App.GameDatabase.GetFleetInfo(this._selectedFleet).SystemID);
			if (this._useDirectRoute)
				return this.App.GameDatabase.GetExploredNodeLinesFromSystem(this.App.LocalPlayer.ID, starSystemInfo.ID).Where<NodeLineInfo>((Func<NodeLineInfo, bool>)(x => x.Health > -1)).Count<NodeLineInfo>() >= GameSession.GetPlayerSystemBoreLineLimit(this.App.GameDatabase, this.App.LocalPlayer.ID);
			return false;
		}

		protected override void OnPanelMessage(string panelName, string msgType, string[] msgParams)
		{
			if (msgType == "button_clicked")
			{
				if (panelName == "gameCancelMissionButton")
				{
					this._canExit = true;
					this.Hide();
				}
				else if (panelName == "gameConfirmMissionButton")
				{
					this._canExit = true;
					this.TryCommitMission();
				}
				else if (panelName == "gameConfirmAndContinueMissionButton")
				{
					this._canExit = false;
					this.TryCommitMission();
				}
				else if (panelName == "gameEnterRebase")
				{
					this.ReBaseToggle = !this.ReBaseToggle;
					this.UpdateCanConfirmMission();
				}
				else if (panelName.StartsWith(this.SystemButton))
				{
					int sysid = int.Parse(panelName.Split('|')[1]);
					if (!this._starMap.Systems.Reverse.ContainsKey(sysid))
						return;
					StarMapSystem starMapSystem = this._starMap.Systems.Reverse.FirstOrDefault<KeyValuePair<int, StarMapSystem>>((Func<KeyValuePair<int, StarMapSystem>, bool>)(x => x.Key == sysid)).Value;
					this._starMap.Select((IGameObject)starMapSystem);
					this._starMap.SetFocus((IGameObject)starMapSystem);
				}
				else if (panelName == "planetsTab")
				{
					this.App.UI.SetVisible(this.App.UI.Path(this.ID, "gameSystemList"), true);
					this.App.UI.SetVisible(this.App.UI.Path(this.ID, "gameFleetList"), false);
					this.App.UI.SetChecked(this.App.UI.Path(this.ID, "fleetMission", "planetsTab"), true);
					this.App.UI.SetChecked(this.App.UI.Path(this.ID, "fleetMission", "fleetsTab"), false);
				}
				else
				{
					if (!(panelName == "fleetsTab"))
						return;
					this.App.UI.SetVisible(this.App.UI.Path(this.ID, "gameSystemList"), false);
					this.App.UI.SetVisible(this.App.UI.Path(this.ID, "gameFleetList"), true);
					this.App.UI.SetChecked(this.App.UI.Path(this.ID, "fleetMission", "planetsTab"), false);
					this.App.UI.SetChecked(this.App.UI.Path(this.ID, "fleetMission", "fleetsTab"), true);
				}
			}
			else
			{
				if (msgType == "list_sel_changed")
					return;
				if (msgType == "dialog_closed")
				{
					if (panelName == this._loaDirectRoute)
					{
						this._useDirectRoute = msgParams[0] == "True";
						this.LoaTryCommitMission();
					}
					else if (panelName == this._zuulBoreMissing)
					{
						switch ((GenericYesNoDialog.YesNoDialogResult)Enum.Parse(typeof(GenericYesNoDialog.YesNoDialogResult), msgParams[0]))
						{
							case GenericYesNoDialog.YesNoDialogResult.Yes:
								this.CommitMission();
								break;
							case GenericYesNoDialog.YesNoDialogResult.No:
								DesignInfo designInfo1 = (DesignInfo)null;
								foreach (DesignInfo designInfo2 in this.App.GameDatabase.GetDesignInfosForPlayer(this.App.LocalPlayer.ID))
								{
									foreach (DesignSectionInfo designSection in designInfo2.DesignSections)
									{
										if (this.App.GameDatabase.AssetDatabase.GetShipSectionAsset(designSection.FilePath).IsBoreShip)
										{
											designInfo1 = designInfo2;
											break;
										}
									}
									if (designInfo1 != null)
										break;
								}
								if (designInfo1 != null)
								{
									ShipItem shipItem = new ShipItem(new ShipInfo()
									{
										DesignID = designInfo1.ID,
										DesignInfo = designInfo1
									});
									++shipItem.NumAdded;
									this._additionalShips.Add(shipItem);
								}
								StarSystemInfo starSystemInfo1 = this._app.GameDatabase.GetStarSystemInfo(this.App.GameDatabase.GetFleetInfo(this._selectedFleet).SystemID);
								if (this.CheckZuulDirectRoute())
								{
									this._zuulBoreRoute = this.App.UI.CreateDialog((Dialog)new GenericQuestionDialog(this.App, App.Localize("@UI_MISSION_CONFIRMATION"), App.Localize("@UI_CONFIRM_BORE_LINE_MISSION"), "dialogBoreRouteQuestion"), null);
									break;
								}
								if (this.CheckZuulNodeHealth())
								{
									this._zuulConfirm = this.App.UI.CreateDialog((Dialog)new GenericQuestionDialog(this.App, App.Localize("@UI_MISSION_CONFIRMATION"), string.Format(App.Localize("@UI_CONFIRM_BORE_LINE_MISSION_MAX"), (object)starSystemInfo1.Name), "dialogGenericQuestion"), null);
									break;
								}
								this.CommitMission();
								break;
						}
					}
					else if (panelName == this._zuulBoreRoute)
					{
						this._useDirectRoute = msgParams[0] == "True";
						StarSystemInfo starSystemInfo2 = this._app.GameDatabase.GetStarSystemInfo(this.App.GameDatabase.GetFleetInfo(this._selectedFleet).SystemID);
						if (this.CheckZuulNodeHealth())
							this._zuulConfirm = this.App.UI.CreateDialog((Dialog)new GenericQuestionDialog(this.App, App.Localize("@UI_MISSION_CONFIRMATION"), string.Format(App.Localize("@UI_CONFIRM_BORE_LINE_MISSION_MAX"), (object)starSystemInfo2.Name), "dialogGenericQuestion"), null);
						else
							this.CommitMission();
					}
					else if (panelName == this._loaShearFleetConfirm)
					{
						if (msgParams[0] == "True")
						{
							this._app.Game.CheckLoaFleetGateCompliancy(this._app.GameDatabase.GetFleetInfo(this._selectedFleet));
							this._fleetWidget.Refresh();
						}
						this._loaFleetCompoSel = this.App.UI.CreateDialog((Dialog)new DialogLoaFleetSelector(this.App, this._missionType, this._app.GameDatabase.GetFleetInfo(this._selectedFleet), false), null);
					}
					else if (panelName == this._loaFleetCompoSel)
					{
						if (!(msgParams[0] != ""))
							return;
						this._app.GameDatabase.UpdateFleetCompositionID(this._selectedFleet, new int?(int.Parse(msgParams[0])));
						Kerberos.Sots.StarFleet.StarFleet.BuildFleetFromComposition(this._app.Game, this._selectedFleet, MissionType.NO_MISSION);
						this.CommitMission();
					}
					else
					{
						if (!(panelName == this._zuulConfirm) || !(msgParams[0] == "True") || !this.CanConfirmMission())
							return;
						this.CommitMission();
					}
				}
				else if (msgType == "checkbox_clicked")
				{
					bool flag = int.Parse(msgParams[0]) > 0;
					if (!(panelName == "gameRebaseToggle"))
						return;
					this.ReBaseToggle = flag;
					this.RefreshMissionDetails(StationType.INVALID_TYPE, 1);
				}
				else
				{
					if (!(msgType == "dialog_opened") || !(panelName == this.ID))
						return;
					this.App.UI.SetVisible(this.ID, true);
					this.App.UI.UnlockUI();
					this.App.GetGameState<StarMapState>().ShowInterface = false;
					this.App.GetGameState<StarMapState>().RightClickEnabled = false;
					this.App.UI.Send((object)"SetWidthProp", (object)"OH_StarMap", (object)"parent:width+280");
					this.TargetSystem = this.TargetSystem;
					StarSystemUI.SyncSystemDetailsWidget(this.App, this.App.UI.Path(this.ID, "systemDetailsWidget"), this.TargetSystem, false, true);
					if (this._systemWidget != null)
						this._systemWidget.Sync(this.TargetSystem);
					this.App.UI.SetVisible(this.App.UI.Path(this.ID, "admiralDetails", "traitsLabel"), false);
					this._app.UI.SetPropertyString(this._app.UI.Path(this.ID, "admiralImage"), "sprite", this.GetDefaultFactionAdmiralSprite(this._app.LocalPlayer.Faction));
					this.OnEnter();
					this.RefreshMissionDetails(StationType.INVALID_TYPE, 1);
					this._shown = true;
				}
			}
		}

		private string GetDefaultFactionAdmiralSprite(Faction faction)
		{
			string empty = string.Empty;
			string str;
			switch (faction.Name)
			{
				case "zuul":
					str = "hordezuul";
					break;
				case "liir_zuul":
					str = "liir";
					break;
				default:
					str = faction.Name;
					break;
			}
			return string.Format("admiral_{0}", (object)str);
		}

		private void CommitMission()
		{
			MissionInfo missionByFleetId = this.App.GameDatabase.GetMissionByFleetID(this._selectedFleet);
			if (missionByFleetId != null)
			{
				foreach (WaypointInfo waypointInfo in this.App.GameDatabase.GetWaypointsByMissionID(missionByFleetId.ID))
					this.App.GameDatabase.RemoveWaypoint(waypointInfo.ID);
				this.App.GameDatabase.RemoveMission(missionByFleetId.ID);
			}
			this.OnCommitMission();
			this.RefreshUI(this.TargetSystem);
			this.Hide();
		}

		public override string[] CloseDialog()
		{
			this.App.UI.GameEvent -= new UIEventGameEvent(this.UICommChannel_GameEvent);
			this._fleetWidget.UnlinkWidgets();
			this._fleetWidget.Dispose();
			this._escorts.Clear();
			this._vitals.Clear();
			this._systemWidget.Terminate();
			return (string[])null;
		}

		protected override void OnUpdate()
		{
			if (!this._shown)
				return;
			this.SelectedFleet = this._fleetWidget.SelectedFleet;
			this._systemWidget.Update();
		}

		public void OnStarmapSelectedObjectChanged(App game, int objectid)
		{
			if (!this._shown || this.TargetSystem == objectid && !this.ReBaseToggle || (objectid == 0 || this.MissionType == MissionType.REACTION))
				return;
			this.RefreshUI(objectid);
		}

		// Fleets that can't take the mission aren't in the list. Says how many there are, and why on hover. Null hides it.
		protected void ShowFleetsThatCantGo(List<FleetInfo> offered)
		{
			if (this._missionType == MissionType.REACTION) // That window doesn't have the line.
				return;
			int count = 0;
			string reasons = "";
			if (offered != null && !this._fleetCentric)
				reasons = new MissionReasons(this.App, this.TargetSystem).CantGo(this._missionType, offered.Select<FleetInfo, int>((Func<FleetInfo, int>)(x => x.ID)), out count);
			string panel = this.App.UI.Path(this.ID, "fleetsCantGo");
			this.App.UI.SetVisible(panel, count > 0);
			if (count == 0)
				return;
			this.App.UI.SetText(this.App.UI.Path(panel, "cantGoLabel"), count == 1 ? App.Localize("@UI_MISSIONREASON_ONE_CANT_GO") : string.Format(App.Localize("@UI_MISSIONREASON_SOME_CANT_GO"), (object)count));
			this.App.UI.SetTooltip(this.App.UI.Path(panel, "cantGoHover"), reasons);
		}

		public void RefreshUI(int targetsystem)
		{
			int lastSystem = this.TargetSystem;
			this.TargetSystem = targetsystem;
			if (this.ReBaseToggle)
				return;
			if (lastSystem != targetsystem && this._baseIsTarget) // The fleet isn't going there anymore.
			{
				this._baseIsTarget = false;
				this.RebaseTarget = new int?(0);
				this.UpdateRebaseUI();
			}
			if (this._fleetCentric)
			{
				this._extraShips.Clear();
				this._fleetWidget.SetSyncedFleets(this.SelectedFleet);
				this.UIListSelectSystem(this.TargetSystem);
			}
			else
			{
				List<FleetInfo> list1 = Kerberos.Sots.StarFleet.StarFleet.CollectAvailableFleets(this.App.Game, this.App.LocalPlayer.ID, this.TargetSystem, this._missionType, true).ToList<FleetInfo>();
				List<int> list2 = list1.Select<FleetInfo, int>((Func<FleetInfo, int>)(x => x.ID)).ToList<int>();
				if (list2.Except<int>((IEnumerable<int>)this._fleetWidget.SyncedFleets).Count<int>() != 0 || this._fleetWidget.SyncedFleets.Except<int>((IEnumerable<int>)list2).Count<int>() != 0)
				{
					this._extraShips.Clear();
					this._fleetWidget.SetSyncedFleets(list1);
				}
				this.ShowFleetsThatCantGo(list1);
			}
			if (!this._fleetCentric)
				this.SelectedFleet = 0;
			this.SelectedPlanet = 0;
			this._fleetWidget.SelectedFleet = this.SelectedFleet;
			if (this._systemWidget != null)
				this._systemWidget.Sync(this.TargetSystem);
			this.PickTargetPlanet();
			this.RefreshMissionDetails(StationType.INVALID_TYPE, 1);
			this.UpdateCanConfirmMission();
		}

		// For missions aimed at a planet. Without it the last system's planet stays picked, and the fleet goes to one system to work on another's.
		protected virtual void PickTargetPlanet()
		{
		}

		protected bool IsInTargetSystem(int planet)
		{
			OrbitalObjectInfo orbital = planet == 0 ? null : this.App.GameDatabase.GetOrbitalObjectInfo(planet);
			return orbital != null && orbital.StarSystemID == this.TargetSystem;
		}

		// A fleet at its base never runs out of supplies, so a patrol there doesn't end and the fleet would never move to its new base.
		private bool IsPatrolAtOwnBase()
		{
			if (this.MissionType != MissionType.PATROL || this.SelectedFleet == 0)
				return false;
			FleetInfo fleet = this.App.GameDatabase.GetFleetInfo(this.SelectedFleet);
			return fleet != null && fleet.SupportingSystemID == this.TargetSystem;
		}

		public void UpdateCanRebaseToTarget()
		{
			// Fleets on these missions always go back to the base they have, or get a new one from the mission itself.
			if (this.IsPatrolAtOwnBase() || this.MissionType == MissionType.EVACUATE || this.MissionType == MissionType.DEPLOY_NPG || this.MissionType == MissionType.GATE || this.MissionType == MissionType.INTERCEPT || (this.MissionType == MissionType.INTERDICTION || this.MissionType == MissionType.INVASION) || (this.MissionType == MissionType.RELOCATION || this.MissionType == MissionType.STRIKE || this.MissionType == MissionType.PIRACY))
			{
				this.ReBaseToggle = false;
				if (this.RebaseTarget.HasValue) // Chosen before the player picked the fleet's own base to patrol.
				{
					this._baseIsTarget = false;
					this.RebaseTarget = new int?(0);
					this.UpdateRebaseUI();
				}
				this._app.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseToggle"), false);
				this._app.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseToggleStn"), false);
				this._app.UI.SetVisible(this.UI.Path(this.ID, "gameEnterRebase"), false);
			}
			else
			{
				this._app.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseToggle"), true);
				this._app.UI.SetVisible(this.UI.Path(this.ID, "gameRebaseToggleStn"), true);
				this._app.UI.SetVisible(this.UI.Path(this.ID, "gameEnterRebase"), true);
				bool flag = false;
				if (this.SelectedFleet != 0)
					flag = this.CompileListOfRelocatableSystemsForFleet(this.SelectedFleet, false).Any<int>();
				this._app.UI.SetEnabled(this.UI.Path(this.ID, "gameEnterRebase"), (flag ? 1 : 0) != 0);
				if (flag)
					return;
				this._rebaseToggle = false;
			}
		}

		private void UICommChannel_GameEvent(string eventName, string[] eventParams)
		{
			// Sent by the fleet list's arrows: design, fleet, ships added. Loa fleets are made of cubes, so there's no ship to order.
			if (eventName != "AddElementsChanged" || eventParams.Length < 3 || this.App.LocalPlayer.Faction.Name == "loa")
				return;
			int designID = int.Parse(eventParams[0]);
			int fleetID = int.Parse(eventParams[1]);
			int count = Math.Max(int.Parse(eventParams[2]), 0);
			App.Log.Trace(string.Format("Extra ships for fleet {0}: {1} of design {2}", (object)fleetID, (object)count, (object)designID), "game");
			if (!this._extraShips.ContainsKey(fleetID))
				this._extraShips[fleetID] = new Dictionary<int, int>();
			this._extraShips[fleetID][designID] = count;
			if (fleetID != this.SelectedFleet)
				return;
			this.RefreshMissionDetails(this.GetSelectedStationtype(), 1);
			this.UpdateCanConfirmMission();
		}

		protected bool LoaTryCommitMission()
		{
			if (this.App.Game.LocalPlayer.Faction == this.App.AssetDatabase.GetFaction("loa"))
			{
				FleetInfo fleetInfo = this._app.GameDatabase.GetFleetInfo(this._selectedFleet);
				int fleetLoaCubeValue = Kerberos.Sots.StarFleet.StarFleet.GetFleetLoaCubeValue(this.App.Game, this._selectedFleet);
				if (fleetInfo.SystemID != this._TargetSystem && fleetLoaCubeValue > Kerberos.Sots.StarFleet.StarFleet.GetMaxLoaFleetCubeMassForTransit(this.App.Game, this.App.LocalPlayer.ID))
					this._loaShearFleetConfirm = this.App.UI.CreateDialog((Dialog)new GenericQuestionDialog(this.App, App.Localize("@UI_LOA_CUBE_GATE_VIOLATION"), string.Format(App.Localize("@UI_LOA_CUBE_GATE_VIOLATION_DESC"), (object)fleetLoaCubeValue.ToString("N0"), (object)Kerberos.Sots.StarFleet.StarFleet.GetMaxLoaFleetCubeMassForTransit(this.App.Game, this.App.LocalPlayer.ID).ToString("N0")), "dialogShearFleetQuestion"), null);
				else
					this._loaFleetCompoSel = this.App.UI.CreateDialog((Dialog)new DialogLoaFleetSelector(this.App, this._missionType, this._app.GameDatabase.GetFleetInfo(this._selectedFleet), false), null);
				return false;
			}
			this.CommitMission();
			return true;
		}

		protected bool TryCommitMission()
		{
			this._additionalShips.Clear();
			if (this.CanConfirmMission() && this.MissionType != MissionType.REACTION)
			{
				if (this.App.Game.LocalPlayer.Faction == this.App.AssetDatabase.GetFaction("loa"))
				{
					if (!this.CheckZuulDirectRoute() || this._missionType == MissionType.DEPLOY_NPG)
						return this.LoaTryCommitMission();
					this._loaDirectRoute = this.App.UI.CreateDialog((Dialog)new GenericQuestionDialog(this.App, App.Localize("@UI_MISSION_CONFIRMATION"), App.Localize("@UI_CONFIRM_DIRECT_PATH"), "dialogDirectRouteQuestion"), null);
					return false;
				}
				if ((this.App.Game.LocalPlayer.Faction == this.App.AssetDatabase.GetFaction("zuul") || this.App.Game.LocalPlayer.Faction == this.App.AssetDatabase.GetFaction("loa")) && (this._selectedFleet != 0 && !Kerberos.Sots.StarFleet.StarFleet.IsSuulkaFleet(this.App.GameDatabase, this.App.GameDatabase.GetFleetInfo(this._selectedFleet))))
				{
					if (this.App.GameDatabase.GetMissionByFleetID(this._selectedFleet) == null && this.CheckZuulHasBore())
					{
						this.App.UI.UnlockUI();
						this._zuulBoreMissing = this.App.UI.CreateDialog((Dialog)new GenericYesNoDialog(this.App, App.Localize("@UI_MISSION_CONFIRMATION"), App.Localize("@UI_CONFIRM_BORE_LINE_MISSION_NOBORE"), "dialogNoBoreQuestion"), null);
						return false;
					}
					if (this.CheckZuulDirectRoute() && GameSession.FleetHasBore(this.App.GameDatabase, this._selectedFleet))
					{
						this._zuulBoreRoute = this.App.UI.CreateDialog((Dialog)new GenericQuestionDialog(this.App, App.Localize("@UI_MISSION_CONFIRMATION"), App.Localize("@UI_CONFIRM_BORE_LINE_MISSION"), "dialogBoreRouteQuestion"), null);
						return false;
					}
				}
				this.CommitMission();
				return true;
			}
			if (this.MissionType != MissionType.REACTION)
				return false;
			this.OnCommitMission();
			this.Hide();
			return true;
		}

		protected void UpdateCanConfirmMission()
		{
			this.CanConfirmMissionChanged(this.CanConfirmMission() && !this.ReBaseToggle && this.CanBuildExtraShips());
			this.UpdateCanRebaseToTarget();
		}

		private void CanConfirmMissionChanged(bool newValue)
		{
			this._canConfirm = newValue;
			this.App.UI.SetEnabled("gameConfirmMissionButton", newValue);
			this.App.UI.SetEnabled("gameConfirmAndContinueMissionButton", newValue);
			this.OnCanConfirmMissionChanged(newValue);
		}

		private FleetInfo GetBestFleet(
		  MissionType missionType,
		  int systemId,
		  IEnumerable<FleetInfo> fleets)
		{
			return fleets.FirstOrDefault<FleetInfo>();
		}

		private IEnumerable<FleetInfo> CollectAvailableFleets(
		  MissionType missionType,
		  int systemId)
		{
			return Kerberos.Sots.StarFleet.StarFleet.CollectAvailableFleets(this.App.Game, this.App.LocalPlayer.ID, systemId, missionType, true);
		}
	}
}
