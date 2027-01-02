// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.UI.TreatyEditDialog
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.Data;
using Kerberos.Sots.Data.TechnologyFramework;
using Kerberos.Sots.ShipFramework;
using Kerberos.Sots.Strategy;
using Kerberos.Sots.Strategy.InhabitedPlanet;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kerberos.Sots.UI
{
	internal class TreatyEditDialog : Dialog
	{
		public static Dictionary<LimitationTreatyType, SpinnerValueDescriptor> LimitationTypeSpinnerDescriptors = new Dictionary<LimitationTreatyType, SpinnerValueDescriptor>()
	{
	  {
		LimitationTreatyType.FleetSize,
		new SpinnerValueDescriptor()
		{
		  min = 1.0,
		  max = 100.0,
		  rateOfChange = 1.0
		}
	  },
	  {
		LimitationTreatyType.ShipClass,
		new SpinnerValueDescriptor()
		{
		  min = 1.0,
		  max = 100.0,
		  rateOfChange = 1.0
		}
	  },
	  {
		LimitationTreatyType.EmpireSize,
		new SpinnerValueDescriptor()
		{
		  min = 1.0,
		  max = 100.0,
		  rateOfChange = 1.0
		}
	  },
	  {
		LimitationTreatyType.ForgeGemWorlds,
		new SpinnerValueDescriptor()
		{
		  min = 1.0,
		  max = 100.0,
		  rateOfChange = 1.0
		}
	  },
	  {
		LimitationTreatyType.StationType,
		new SpinnerValueDescriptor()
		{
		  min = 1.0,
		  max = 100.0,
		  rateOfChange = 1.0
		}
	  }
	};
		public static List<LimitationTreatyType> EnableGroupList = new List<LimitationTreatyType>()
	{
	  LimitationTreatyType.ShipClass,
	  LimitationTreatyType.Weapon,
	  LimitationTreatyType.ResearchTree,
	  LimitationTreatyType.ResearchTech,
	  LimitationTreatyType.StationType
	};
		public static List<LimitationTreatyType> EnableValueList = new List<LimitationTreatyType>()
	{
	  LimitationTreatyType.FleetSize,
	  LimitationTreatyType.ShipClass,
	  LimitationTreatyType.EmpireSize,
	  LimitationTreatyType.ForgeGemWorlds,
	  LimitationTreatyType.StationType
	};
		public static Dictionary<ShipClass, string> ShipClassLimitationGroups = new Dictionary<ShipClass, string>()
	{
	  {
		ShipClass.Cruiser,
		"@SHIPCLASSES_CRUISER"
	  },
	  {
		ShipClass.Dreadnought,
		"@SHIPCLASSES_DREADNOUGHT"
	  },
	  {
		ShipClass.Leviathan,
		"@SHIPCLASSES_LEVIATHAN"
	  }
	};
		public static Dictionary<StationType, string> StationTypeLimitationGroups = new Dictionary<StationType, string>()
	{
	  {
		StationType.CIVILIAN,
		"@STATION_TYPE_CIVILIAN"
	  },
	  {
		StationType.DEFENCE,
		"@STATION_TYPE_DEFENCE"
	  },
	  {
		StationType.DIPLOMATIC,
		"@STATION_TYPE_DIPLOMATIC"
	  },
	  {
		StationType.GATE,
		"@STATION_TYPE_GATE"
	  },
	  {
		StationType.MINING,
		"@STATION_TYPE_MINING"
	  },
	  {
		StationType.NAVAL,
		"@STATION_TYPE_NAVAL"
	  },
	  {
		StationType.SCIENCE,
		"@STATION_TYPE_SCIENCE"
	  }
	};
		public static Dictionary<TreatyType, string> TreatyTypeLocMap = new Dictionary<TreatyType, string>()
	{
	  {
		TreatyType.Armistice,
		"@UI_TREATY_ARMISTICE"
	  },
	  {
		TreatyType.Trade,
		"@UI_TREATY_TRADE"
	  },
	  {
		TreatyType.Limitation,
		"@UI_TREATY_LIMITATION"
	  },
	  {
		TreatyType.Incorporate,
		"@UI_TREATY_INCORPORATE"
	  },
	  {
		TreatyType.Protectorate,
		"@UI_TREATY_PROTECTORATE"
	  }
	};
		public static Dictionary<LimitationTreatyType, string> LimitationTreatyTypeLocMap = new Dictionary<LimitationTreatyType, string>()
	{
	  {
		LimitationTreatyType.EmpireSize,
		"@UI_TREATY_LIMITATION_EMPIRESIZE"
	  },
	  {
		LimitationTreatyType.FleetSize,
		"@UI_TREATY_LIMITATION_FLEETSIZE"
	  },
	  {
		LimitationTreatyType.ForgeGemWorlds,
		"@UI_TREATY_LIMITATION_FORGEGEMWORLD"
	  },
	  {
		LimitationTreatyType.ResearchTech,
		"@UI_TREATY_LIMITATION_RESEARCH"
	  },
	  {
		LimitationTreatyType.ResearchTree,
		"@UI_TREATY_LIMITATION_RESEARCHTREE"
	  },
	  {
		LimitationTreatyType.ShipClass,
		"@UI_TREATY_LIMITATION_SHIPCLASS"
	  },
	  {
		LimitationTreatyType.StationType,
		"@UI_TREATY_LIMITATION_STATIONTYPE"
	  },
	  {
		LimitationTreatyType.Weapon,
		"@UI_TREATY_LIMITATION_WEAPON"
	  }
	};
		public static Dictionary<IncentiveType, string> IncentiveTypeLocMap = new Dictionary<IncentiveType, string>()
	{
	  {
		IncentiveType.Savings,
		"@UI_TREATY_INCENTIVE_SAVINGS"
	  }
	};
		public static Dictionary<ConsequenceType, string> ConsequenceTypeLocMap = new Dictionary<ConsequenceType, string>()
	{
	  {
		ConsequenceType.DiplomaticPointPenalty,
		"@UI_TREATY_CONSEQUENCE_DIPLOMATIC_POINTS"
	  },
	  {
		ConsequenceType.DiplomaticStatusPenalty,
		"@UI_TREATY_CONSEQUENCE_DIPLOMATIC_STATUS"
	  },
	  {
		ConsequenceType.Fine,
		"@UI_TREATY_CONSEQUENCE_FINE"
	  },
	  {
		ConsequenceType.Sanction,
		"@UI_TREATY_CONSEQUENCE_SANCTION"
	  },
	  {
		ConsequenceType.Trade,
		"@UI_TREATY_CONSEQUENCE_TRADE"
	  },
	  {
		ConsequenceType.War,
		"@UI_TREATY_CONSEQUENCE_WAR"
	  }
	};
		public static Dictionary<DiplomacyState, string> ArmisticeTypeLocMap = new Dictionary<DiplomacyState, string>()
	{
	  {
		DiplomacyState.WAR,
		"@UI_DIPLOMACY_STATE_WAR"
	  },
	  {
		DiplomacyState.CEASE_FIRE,
		"@UI_DIPLOMACY_STATE_CEASE_FIRE"
	  },
	  {
		DiplomacyState.NON_AGGRESSION,
		"@UI_DIPLOMACY_STATE_NON_AGGRESSION"
	  },
	  {
		DiplomacyState.NEUTRAL,
		"@UI_DIPLOMACY_STATE_NEUTRAL"
	  },
	  {
		DiplomacyState.PEACE,
		"@UI_DIPLOMACY_STATE_PEACE"
	  },
	  {
		DiplomacyState.ALLIED,
		"@UI_DIPLOMACY_STATE_ALLIED"
	  }
	};
		private int? _selectedConsequence = new int?();
		private int? _selectedIncentive = new int?();
		private string _consequenceDialogId = "";
		private string _incentiveDialogId = "";
		private const string _armisticePanel = "pnlArmisticePanel";
		private const string _durationPanel = "pnlDurationPanel";
		private const string _durationField = "txtDuration";
		private const string _limitationPanel = "pnlLimitationPanel";
		private const string _consequenceList = "lstConsequences";
		private const string _incentivesList = "lstIncentives";
		private const string _armisticeTypeList = "lstArmisticeType";
		private const string _treatyTypeList = "lstTreatyType";
		private const string _limitationTypeList = "lstLimitationType";
		private const string _limitationGroupList = "lstLimitationGroup";
		private const string _limitationValue = "txtLimitationValue";
		private const string _doneButton = "btnDone";
		private const string _cancelButton = "btnCancel";
		private const string _removeConsequenceButton = "btnRemoveConsequence";
		private const string _editConsequenceButton = "btnEditConsequence";
		private const string _addConsequenceButton = "btnAddConsequence";
		private const string _removeIncentiveButton = "btnRemoveIncentive";
		private const string _editIncentiveButton = "btnEditIncentive";
		private const string _addIncentiveButton = "btnAddIncentive";
		private bool hasTreaty;
		private TreatyInfo _editedTreaty;
		private PlayerInfo _receivingPlayer;
		private ValueBoundSpinner _durationSpinner;
		private ValueBoundSpinner _limitationValueSpinner;

		private Dictionary<DiplomacyStateChange, int> StateChangeMap
		{
			get
			{
				return this._app.AssetDatabase.DiplomacyStateChangeMap;
			}
		}

		public TreatyEditDialog(App game, TreatyInfo treaty, string template = "TreatyConfigurationPopup")
		  : base(game, template)
		{
			this._editedTreaty = treaty;
		}

		public TreatyEditDialog(App game, int OpposingPlayerId, string template = "TreatyConfigurationPopup")
		  : base(game, template)
		{
			this._editedTreaty = (TreatyInfo)new LimitationTreatyInfo();
			this._editedTreaty.InitiatingPlayerId = this._app.Game.LocalPlayer.ID;
			this._editedTreaty.ReceivingPlayerId = OpposingPlayerId;
			this._editedTreaty.Type = TreatyType.Armistice;
			this._editedTreaty.StartingTurn = this._app.GameDatabase.GetTurnCount() + 1;
		}

		public override void Initialize()
		{
			this.InitializePanel();
			this._receivingPlayer = this._app.GameDatabase.GetPlayerInfo(this._editedTreaty.ReceivingPlayerId);
			DiplomacyUI.SyncPanelColor(this._app, this._app.UI.Path(this.ID, "pnlBackground"), this._receivingPlayer.PrimaryColor);
			this.hasTreaty = true;
			this.SyncTreatyEditor();
			this._durationSpinner = new ValueBoundSpinner(this.UI, "spnDuration", 0.0, 500.0, 0.0, 1.0);
			this._limitationValueSpinner = new ValueBoundSpinner(this.UI, "spnLimitationValue", 1.0, (double)int.MaxValue, 1.0, 1.0);
			this._durationSpinner.ValueChanged += new ValueChangedEventHandler(this._durationSpinner_ValueChanged);
			this._limitationValueSpinner.ValueChanged += new ValueChangedEventHandler(this._limitationValueSpinner_ValueChanged);
			if (this._receivingPlayer.isStandardPlayer)
				return;
			this._editedTreaty.Type = TreatyType.Incorporate;
			this.SyncTreatyEditor();
		}

		private void _limitationValueSpinner_ValueChanged(object sender, ValueChangedEventArgs e)
		{
			LimitationTreatyInfo editedTreaty = (LimitationTreatyInfo)this._editedTreaty;
			editedTreaty.LimitationAmount = (float)e.NewValue;
			this._app.UI.SetText("txtLimitationValue", editedTreaty.LimitationAmount.ToString());
			this.SyncLimitNotes();
		}

		private void _durationSpinner_ValueChanged(object sender, ValueChangedEventArgs e)
		{
			this.SetDuration((int)e.NewValue);
			this._app.UI.SetText("txtDuration", this._editedTreaty.Duration.ToString());
		}

		// 0 means it never runs out. The length is part of the price, so a negative one would pay you.
		private void SetDuration(int turns)
		{
			this._editedTreaty.Duration = Math.Max(0, Math.Min(turns, (int)this._durationSpinner.MaxValue));
			this._durationSpinner.FollowValue((double)this._editedTreaty.Duration);
			this.SyncRDPCost(this._editedTreaty);
		}

		// What's left after everything else you've offered and they haven't answered yet.
		private double GetMoneyToGive(TreatyIncentiveInfo gift)
		{
			int me = this._editedTreaty.InitiatingPlayerId;
			IEnumerable<TreatyInfo> waiting = this._app.GameDatabase.GetTreatyInfos().Where<TreatyInfo>(x => x.InitiatingPlayerId == me && !x.Active && !x.Removed && x.ID != this._editedTreaty.ID);
			double promised = waiting.SelectMany<TreatyInfo, TreatyIncentiveInfo>(x => x.Incentives).Concat<TreatyIncentiveInfo>(this._editedTreaty.Incentives.Where<TreatyIncentiveInfo>(x => x != gift)).Sum<TreatyIncentiveInfo>(x => Math.Max(0.0, (double)x.IncentiveValue));
			return this._app.GameDatabase.GetPlayerInfo(me).Savings - promised;
		}

		public void InitializePanel()
		{
			DiplomacyState stateBetweenPlayers = this._app.GameDatabase.GetDiplomacyStateBetweenPlayers(this._editedTreaty.InitiatingPlayerId, this._editedTreaty.ReceivingPlayerId);
			this._app.UI.ClearItems("lstLimitationType");
			foreach (LimitationTreatyType index in Enum.GetValues(typeof(LimitationTreatyType)))
				this._app.UI.AddItem("lstLimitationType", string.Empty, (int)index, App.Localize(TreatyEditDialog.LimitationTreatyTypeLocMap[index]));
			this._app.UI.ClearItems("lstArmisticeType");
			foreach (DiplomacyState armisticeTypeMove in this.GetArmisticeOptions(stateBetweenPlayers))
				this._app.UI.AddItem("lstArmisticeType", string.Empty, (int)armisticeTypeMove, string.Format("{0} ({1} {2})", (object)App.Localize(TreatyEditDialog.ArmisticeTypeLocMap[armisticeTypeMove]), (object)this.GetArmisticeCost(armisticeTypeMove), (object)App.Localize("@DIPLOMACY_RDP")));
		}

		// Cheapest first
		private IEnumerable<DiplomacyState> GetArmisticeOptions(DiplomacyState currentState)
		{
			return this.GetArmisticeTypeMoves(currentState).OrderBy<DiplomacyState, int>(x => this.GetArmisticeCost(x));
		}

		private int GetArmisticeCost(DiplomacyState state)
		{
			return this._app.Game.GetTreatyRdpCost(new ArmisticeTreatyInfo()
			{
				InitiatingPlayerId = this._editedTreaty.InitiatingPlayerId,
				ReceivingPlayerId = this._editedTreaty.ReceivingPlayerId,
				Type = TreatyType.Armistice,
				SuggestedDiplomacyState = state
			});
		}

		// Below this chance the window says an AI is unlikely to agree.
		private const double UnlikelyOdds = 0.25;

		// General points only count for half, so say what's really there to spend. Also warn when an AI will probably refuse.
		private string GetArmisticeNote()
		{
			int me = this._editedTreaty.InitiatingPlayerId;
			int them = this._editedTreaty.ReceivingPlayerId;
			string note = string.Format(App.Localize("@UI_TREATY_RDP_TO_SPEND"), (object)this._app.GameDatabase.GetPlayerInfo(me).GetTotalDiplomacyPoints(this._app.GameDatabase.GetPlayerFactionID(them)));
			StrategicAI ai = this._app.Game.GetPlayerObject(them).GetAI();
			ArmisticeTreatyInfo offer = this._editedTreaty as ArmisticeTreatyInfo;
			if (ai == null || offer == null || offer.SuggestedDiplomacyState < DiplomacyState.CEASE_FIRE || ai.GetArmisticeOdds(offer) >= TreatyEditDialog.UnlikelyOdds)
				return note;
			int length = ai.GetWarLength(me);
			if (!this._app.GameDatabase.GetAIPeace() || this._app.GameDatabase.GetDiplomacyStateBetweenPlayers(me, them) != DiplomacyState.WAR || length >= StrategicAI.TruceTurns)
				return note + "\n" + App.Localize("@UI_TREATY_UNLIKELY");
			int started = this._app.GameDatabase.GetTurnCount() - length;
			return note + "\n" + string.Format(App.Localize("@UI_TREATY_WAR_TOO_NEW"), (object)started, (object)(started + StrategicAI.TruceTurns));
		}

		private List<DiplomacyState> GetArmisticeTypeMoves(DiplomacyState currentState)
		{
			List<DiplomacyState> diplomacyStateList = new List<DiplomacyState>();
			foreach (DiplomacyStateChange key in this.StateChangeMap.Keys)
			{
				if (key.lower == currentState)
				{
					List<DiplomacyState> armisticeTypeMoves = this.GetArmisticeTypeMoves(key.upper);
					if (!armisticeTypeMoves.Contains(key.upper))
						armisticeTypeMoves.Add(key.upper);
					foreach (DiplomacyState diplomacyState in armisticeTypeMoves)
					{
						if (!diplomacyStateList.Contains(diplomacyState))
							diplomacyStateList.Add(diplomacyState);
					}
				}
			}
			return diplomacyStateList;
		}

		public void SyncTreatyEditor()
		{
			this._app.UI.ClearItems("lstTreatyType");
			DiplomacyState stateBetweenPlayers = this._app.GameDatabase.GetDiplomacyStateBetweenPlayers(this._editedTreaty.InitiatingPlayerId, this._editedTreaty.ReceivingPlayerId);
			if (this._receivingPlayer.isStandardPlayer)
			{
				if (this._durationSpinner != null)
					this._durationSpinner.SetEnabled(true);
				this._app.UI.AddItem("lstTreatyType", string.Empty, 0, App.Localize(TreatyEditDialog.TreatyTypeLocMap[TreatyType.Armistice]));
				if (stateBetweenPlayers != DiplomacyState.WAR)
					this._app.UI.AddItem("lstTreatyType", string.Empty, 2, App.Localize(TreatyEditDialog.TreatyTypeLocMap[TreatyType.Limitation]));
				if ((!this._app.AssetDatabase.GetFaction(this._app.GameDatabase.GetPlayerFactionID(this._editedTreaty.InitiatingPlayerId)).IsFactionIndependentTrader() || this._app.GameDatabase.GetPlayerFactionID(this._editedTreaty.InitiatingPlayerId) == this._app.GameDatabase.GetPlayerFactionID(this._editedTreaty.ReceivingPlayerId)) && (stateBetweenPlayers == DiplomacyState.NON_AGGRESSION || stateBetweenPlayers == DiplomacyState.PEACE || stateBetweenPlayers == DiplomacyState.ALLIED) || this._app.GameDatabase.GetPlayerFaction(this._editedTreaty.InitiatingPlayerId).Name == "morrigi" && (stateBetweenPlayers == DiplomacyState.CEASE_FIRE || stateBetweenPlayers == DiplomacyState.NON_AGGRESSION || (stateBetweenPlayers == DiplomacyState.PEACE || stateBetweenPlayers == DiplomacyState.ALLIED)))
					this._app.UI.AddItem("lstTreatyType", string.Empty, 1, App.Localize(TreatyEditDialog.TreatyTypeLocMap[TreatyType.Trade]));
			}
			else
			{
				this.hasTreaty = false;
				if (this._durationSpinner != null)
					this._durationSpinner.SetEnabled(false);
				if (this._app.GetStratModifier<bool>(StratModifiers.AllowIncorporate, this._editedTreaty.InitiatingPlayerId))
				{
					this._app.UI.AddItem("lstTreatyType", string.Empty, 4, App.Localize(TreatyEditDialog.TreatyTypeLocMap[TreatyType.Incorporate]));
					this.hasTreaty = true;
				}
				if (this._app.GetStratModifier<bool>(StratModifiers.AllowProtectorate, this._editedTreaty.InitiatingPlayerId) && !this._app.GameDatabase.GetTreatyInfos().ToList<TreatyInfo>().Any<TreatyInfo>((Func<TreatyInfo, bool>)(x =>
			   {
				   if (x.ReceivingPlayerId == this._editedTreaty.ReceivingPlayerId)
					   return x.Active;
				   return false;
			   })))
				{
					this._app.UI.AddItem("lstTreatyType", string.Empty, 3, App.Localize(TreatyEditDialog.TreatyTypeLocMap[TreatyType.Protectorate]));
					this.hasTreaty = true;
				}
				this._app.UI.SetEnabled("btnDone", this.hasTreaty);
			}
			this._app.UI.SetSelection("lstTreatyType", (int)this._editedTreaty.Type);
			this.SyncIncentives();
			this.SyncTreatyTypePanels();
		}

		public void SyncTreatyTypePanels()
		{
			if (this._editedTreaty.Type == TreatyType.Armistice)
			{
				this._app.UI.SetVisible("pnlArmisticePanel", true);
				this._app.UI.SetVisible("pnlDurationPanel", false);
				int receivingPlayerId = this._editedTreaty.ReceivingPlayerId;
				int id = this._editedTreaty.ID;
				if (!typeof(ArmisticeTreatyInfo).IsAssignableFrom(this._editedTreaty.GetType()))
				{
					ArmisticeTreatyInfo armistice = new ArmisticeTreatyInfo() { Duration = this._editedTreaty.Duration };
					armistice.Incentives.AddRange(this._editedTreaty.Incentives);
					this._editedTreaty = (TreatyInfo)armistice;
					this._editedTreaty.ID = id;
					this._editedTreaty.InitiatingPlayerId = this._app.Game.LocalPlayer.ID;
					this._editedTreaty.ReceivingPlayerId = receivingPlayerId;
					this._editedTreaty.Type = TreatyType.Armistice;
					armistice.SuggestedDiplomacyState = this.GetArmisticeOptions(this._app.GameDatabase.GetDiplomacyStateBetweenPlayers(this._editedTreaty.InitiatingPlayerId, receivingPlayerId)).FirstOrDefault<DiplomacyState>();
					this._editedTreaty.StartingTurn = this._app.GameDatabase.GetTurnCount() + 1;
				}
				ArmisticeTreatyInfo editedTreaty = (ArmisticeTreatyInfo)this._editedTreaty;
				this._app.UI.SetEnabled("btnDone", editedTreaty.SuggestedDiplomacyState >= DiplomacyState.CEASE_FIRE);
				this._app.UI.SetSelection("lstArmisticeType", (int)editedTreaty.SuggestedDiplomacyState);
				this._app.UI.SetText("lblArmisticeNote", this.GetArmisticeNote());
				this._app.UI.SetVisible("lblArmisticeNote", true);
			}
			else
			{
				this._app.UI.SetVisible("pnlArmisticePanel", false);
				this._app.UI.SetVisible("lblArmisticeNote", false);
				this._app.UI.SetVisible("pnlDurationPanel", true);
				// SetValue would ask for the cost before the treaty below matches its type.
				if (this._durationSpinner != null)
					this._durationSpinner.FollowValue((double)this._editedTreaty.Duration);
				this._app.UI.SetPropertyString("txtDuration", "text", this._editedTreaty.Duration.ToString());
				bool flag = this._editedTreaty.Type == TreatyType.Limitation;
				this._app.UI.SetVisible("pnlLimitationPanel", flag);
				if (!flag)
					return;
				int receivingPlayerId = this._editedTreaty.ReceivingPlayerId;
				int id = this._editedTreaty.ID;
				if (!typeof(LimitationTreatyInfo).IsAssignableFrom(this._editedTreaty.GetType()))
				{
					LimitationTreatyInfo limitation = new LimitationTreatyInfo() { Duration = this._editedTreaty.Duration };
					limitation.Incentives.AddRange(this._editedTreaty.Incentives);
					this._editedTreaty = (TreatyInfo)limitation;
					this._editedTreaty.ID = id;
					this._editedTreaty.InitiatingPlayerId = this._app.Game.LocalPlayer.ID;
					this._editedTreaty.ReceivingPlayerId = receivingPlayerId;
					this._editedTreaty.Type = TreatyType.Limitation;
					this._editedTreaty.StartingTurn = this._app.GameDatabase.GetTurnCount() + 1;
				}
				LimitationTreatyInfo editedTreaty = (LimitationTreatyInfo)this._editedTreaty;
				this._app.UI.SetSelection("lstLimitationType", (int)editedTreaty.LimitationType);
				this._app.UI.SetEnabled("txtLimitationValue", TreatyEditDialog.EnableValueList.Contains(editedTreaty.LimitationType));
				this._app.UI.SetEnabled("lstLimitationGroup", TreatyEditDialog.EnableGroupList.Contains(editedTreaty.LimitationType));
				if (TreatyEditDialog.LimitationTypeSpinnerDescriptors.ContainsKey(editedTreaty.LimitationType))
				{
					this._limitationValueSpinner.SetValue((double)editedTreaty.LimitationAmount);
					this._limitationValueSpinner.SetValueDescriptor(TreatyEditDialog.LimitationTypeSpinnerDescriptors[editedTreaty.LimitationType]);
					editedTreaty.LimitationAmount = (float)this._limitationValueSpinner.Value;
					this._app.UI.SetPropertyString("txtLimitationValue", "text", editedTreaty.LimitationAmount.ToString());
				}
				this.SyncConsequences();
				this.SyncLimitationGroup(editedTreaty.LimitationType);
			}
		}

		// You have to keep to it too.
		private void SyncLimitNotes()
		{
			LimitationTreatyInfo limitation = this._editedTreaty as LimitationTreatyInfo;
			string note = string.Empty;
			if (limitation != null && limitation.LimitationType == LimitationTreatyType.Weapon && !string.IsNullOrEmpty(limitation.LimitationGroup))
				note = string.Format(App.Localize("@UI_TREATY_WEAPON_YOUR_SHIPS"), (object)GameSession.CountShipsWithWeapon(this._app.GameDatabase, limitation.InitiatingPlayerId, limitation.LimitationGroup));
			this._app.UI.SetText("lblWeaponNote", note);
			bool picked = limitation != null && (!TreatyEditDialog.EnableGroupList.Contains(limitation.LimitationType) || !string.IsNullOrEmpty(limitation.LimitationGroup));
			this._app.UI.SetText("lblBreaksNote", picked && GameSession.BreaksLimit(this._app.GameDatabase, limitation, limitation.InitiatingPlayerId) ? App.Localize("@UI_TREATY_YOU_BREAK_IT") : string.Empty);
		}

		private void SyncLimitationGroup(LimitationTreatyType ltt)
		{
			this.SyncLimitNotes();
			this._app.UI.ClearItems("lstLimitationGroup");
			switch (ltt)
			{
				case LimitationTreatyType.ShipClass:
					using (Dictionary<ShipClass, string>.Enumerator enumerator = TreatyEditDialog.ShipClassLimitationGroups.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							KeyValuePair<ShipClass, string> current = enumerator.Current;
							this._app.UI.AddItem("lstLimitationGroup", string.Empty, (int)current.Key, App.Localize(current.Value));
						}
						break;
					}
				case LimitationTreatyType.Weapon:
					// The hidden ones are ammunition and monster weapons that no empire can fit. Drones, pods and shuttles are little ships, and designs don't always say they're weapons.
					using (IEnumerator<LogicalWeapon> enumerator = this._app.AssetDatabase.Weapons.Where<LogicalWeapon>(x => x.IsVisible && x.PayloadType != Kerberos.Sots.Data.WeaponFramework.WeaponEnums.PayloadTypes.BattleRider).OrderBy<LogicalWeapon, string>(x => x.Name).GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							LogicalWeapon current = enumerator.Current;
							this._app.UI.AddItem("lstLimitationGroup", string.Empty, current.UniqueWeaponID, current.Name);
						}
						break;
					}
				case LimitationTreatyType.ResearchTree:
					int userItemId = 0;
					using (List<TechFamily>.Enumerator enumerator = this._app.AssetDatabase.MasterTechTree.TechFamilies.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							TechFamily current = enumerator.Current;
							this._app.UI.AddItem("lstLimitationGroup", string.Empty, userItemId, current.Name);
							++userItemId;
						}
						break;
					}
				case LimitationTreatyType.ResearchTech:
					using (IEnumerator<Tech> enumerator = this._app.AssetDatabase.MasterTechTree.Technologies.OrderBy<Tech, string>(x => x.Name).GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							Tech current = enumerator.Current;
							int techId = this._app.GameDatabase.GetTechID(current.Id);
							PlayerTechInfo playerTechInfo1 = this._app.GameDatabase.GetPlayerTechInfo(this._editedTreaty.InitiatingPlayerId, techId);
							PlayerTechInfo playerTechInfo2 = this._app.GameDatabase.GetPlayerTechInfo(this._editedTreaty.ReceivingPlayerId, techId);
							if (playerTechInfo1 != null && playerTechInfo1.State != TechStates.Researched && (playerTechInfo1.State != TechStates.Researching && playerTechInfo2 != null) && (playerTechInfo2.State != TechStates.Researched && playerTechInfo2.State != TechStates.Researching))
								this._app.UI.AddItem("lstLimitationGroup", string.Empty, techId, current.Name);
						}
						break;
					}
				case LimitationTreatyType.StationType:
					using (Dictionary<StationType, string>.Enumerator enumerator = TreatyEditDialog.StationTypeLimitationGroups.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							KeyValuePair<StationType, string> current = enumerator.Current;
							this._app.UI.AddItem("lstLimitationGroup", string.Empty, (int)current.Key, App.Localize(current.Value));
						}
						break;
					}
			}
		}

		// The lists these go in use treatyListItem, with the amount on the right.
		public static void AddLine(App app, string list, int id, TreatyIncentiveInfo gift)
		{
			TreatyEditDialog.AddLine(app, list, id, TreatyEditDialog.IncentiveTypeLocMap[gift.Type], ((double)gift.IncentiveValue).ToString("0"));
		}

		public static void AddLine(App app, string list, int id, TreatyConsequenceInfo penalty)
		{
			// War and the like have no amount.
			bool hasAmount = ConsequenceEditDialog.ConsequenceTypeSpinnerDescriptors.ContainsKey(penalty.Type);
			TreatyEditDialog.AddLine(app, list, id, TreatyEditDialog.ConsequenceTypeLocMap[penalty.Type], hasAmount ? ((double)penalty.ConsequenceValue).ToString("0") : string.Empty);
		}

		private static void AddLine(App app, string list, int id, string name, string amount)
		{
			app.UI.AddItem(list, string.Empty, id, string.Empty);
			string item = app.UI.GetItemGlobalID(list, string.Empty, id, string.Empty);
			app.UI.SetText(app.UI.Path(item, "lblHeader"), App.Localize(name));
			app.UI.SetText(app.UI.Path(item, "lblValue"), amount);
		}

		private void SyncConsequences()
		{
			this._app.UI.ClearItems("lstConsequences");
			for (int userItemId = 0; userItemId < this._editedTreaty.Consequences.Count; ++userItemId)
			{
				TreatyEditDialog.AddLine(this._app, "lstConsequences", userItemId, this._editedTreaty.Consequences[userItemId]);
			}
			if (!this._selectedConsequence.HasValue)
				return;
			this._app.UI.SetSelection("lstConsequences", this._selectedConsequence.Value);
		}

		private void SyncIncentives()
		{
			this._app.UI.ClearItems("lstIncentives");
			for (int userItemId = 0; userItemId < this._editedTreaty.Incentives.Count; ++userItemId)
			{
				if (this._editedTreaty.Incentives[userItemId].Type != IncentiveType.Savings || this._app.LocalPlayer.PlayerInfo.CanDebtSpend(this._app.AssetDatabase))
				{
					TreatyEditDialog.AddLine(this._app, "lstIncentives", userItemId, this._editedTreaty.Incentives[userItemId]);
				}
			}
			this._app.UI.SetEnabled("btnAddIncentive", this.GetMoneyToGive(null) >= 1.0);
			// A gift can change how likely they are to agree.
			if (this._editedTreaty is ArmisticeTreatyInfo)
				this._app.UI.SetText("lblArmisticeNote", this.GetArmisticeNote());
			if (!this._selectedIncentive.HasValue)
				return;
			this._app.UI.SetSelection("lstIncentives", this._selectedIncentive.Value);
		}

		private void SyncRDPCost(TreatyInfo ti)
		{
			int treatyRdpCost = this._app.Game.GetTreatyRdpCost(ti);
			this._app.UI.SetButtonText("btnDone", string.Format("{0} ({1}: {2})", (object)App.Localize("@UI_GENERAL_DONE"), (object)App.Localize("@DIPLOMACY_RDP"), (object)treatyRdpCost));
			bool flag = true;
			if (this._editedTreaty.Type == TreatyType.Armistice)
				flag = ((ArmisticeTreatyInfo)this._editedTreaty).SuggestedDiplomacyState >= DiplomacyState.CEASE_FIRE;
			LimitationTreatyInfo limitation = this._editedTreaty as LimitationTreatyInfo;
			if (this._editedTreaty.Type == TreatyType.Limitation && limitation != null && TreatyEditDialog.EnableGroupList.Contains(limitation.LimitationType))
				flag = !string.IsNullOrEmpty(limitation.LimitationGroup);
			this._app.UI.SetEnabled("btnDone", treatyRdpCost <= this._app.GameDatabase.GetPlayerInfo(this._app.LocalPlayer.ID).GetTotalDiplomacyPoints(this._app.GameDatabase.GetPlayerFactionID(ti.ReceivingPlayerId)) && this.hasTreaty && flag);
		}

		// Disabled boxes let go of the keyboard. Otherwise what you type for a gift or a penalty goes into the treaty's box.
		private string OpenAmountWindow(Dialog window)
		{
			this._app.UI.SetEnabled("txtDuration", false);
			this._app.UI.SetEnabled("txtLimitationValue", false);
			return this._app.UI.CreateDialog(window, null);
		}

		protected override void OnPanelMessage(string panelId, string msgType, string[] msgParams)
		{
			if (this._durationSpinner.TryPanelMessage(panelId, msgType, msgParams, PanelBinding.PanelMessageTargetFlags.Self | PanelBinding.PanelMessageTargetFlags.Recursive) || this._limitationValueSpinner.TryPanelMessage(panelId, msgType, msgParams, PanelBinding.PanelMessageTargetFlags.Self | PanelBinding.PanelMessageTargetFlags.Recursive))
				return;
			if (msgType == "list_sel_changed")
			{
				if (panelId == "lstTreatyType")
				{
					this._editedTreaty.Type = (TreatyType)int.Parse(msgParams[0]);
					this.SyncTreatyTypePanels();
					this.SyncRDPCost(this._editedTreaty);
				}
				else if (panelId == "lstLimitationType")
				{
					LimitationTreatyInfo editedTreaty = (LimitationTreatyInfo)this._editedTreaty;
					LimitationTreatyType limitationType = (LimitationTreatyType)int.Parse(msgParams[0]);
					if (editedTreaty.LimitationType != limitationType)
						editedTreaty.LimitationGroup = null; // each kind of limit has its own list
					editedTreaty.LimitationType = limitationType;
					this._app.UI.SetEnabled("txtLimitationValue", TreatyEditDialog.EnableValueList.Contains(limitationType));
					this._app.UI.SetEnabled("lstLimitationGroup", TreatyEditDialog.EnableGroupList.Contains(limitationType));
					if (TreatyEditDialog.EnableValueList.Contains(editedTreaty.LimitationType))
					{
						this._limitationValueSpinner.SetValueDescriptor(TreatyEditDialog.LimitationTypeSpinnerDescriptors[editedTreaty.LimitationType]);
						editedTreaty.LimitationAmount = (float)this._limitationValueSpinner.Value;
						this._app.UI.SetPropertyString("txtLimitationValue", "text", editedTreaty.LimitationAmount.ToString());
					}
					this.SyncLimitationGroup(editedTreaty.LimitationType);
					this._app.UI.ClearSelection("lstLimitationGroup");
					this.SyncRDPCost((TreatyInfo)editedTreaty);
				}
				else if (panelId == "lstArmisticeType")
				{
					ArmisticeTreatyInfo editedTreaty = (ArmisticeTreatyInfo)this._editedTreaty;
					editedTreaty.SuggestedDiplomacyState = (DiplomacyState)int.Parse(msgParams[0]);
					this._app.UI.SetText("lblArmisticeNote", this.GetArmisticeNote());
					this.SyncRDPCost((TreatyInfo)editedTreaty);
				}
				else if (panelId == "lstLimitationGroup")
				{
					if (int.Parse(msgParams[0]) == -1)
						return;
					LimitationTreatyInfo editedTreaty = (LimitationTreatyInfo)this._editedTreaty;
					switch (editedTreaty.LimitationType)
					{
						case LimitationTreatyType.ShipClass:
							editedTreaty.LimitationGroup = msgParams[0];
							break;
						case LimitationTreatyType.Weapon:
							int weaponId = int.Parse(msgParams[0]);
							editedTreaty.LimitationGroup = this._app.AssetDatabase.Weapons.First<LogicalWeapon>(x => x.UniqueWeaponID == weaponId).FileName;
							break;
						case LimitationTreatyType.ResearchTree:
							editedTreaty.LimitationGroup = this._app.AssetDatabase.MasterTechTree.TechFamilies[int.Parse(msgParams[0])].Id;
							break;
						case LimitationTreatyType.ResearchTech:
							editedTreaty.LimitationGroup = msgParams[0];
							break;
						case LimitationTreatyType.StationType:
							editedTreaty.LimitationGroup = msgParams[0];
							break;
					}
					this.SyncLimitNotes();
					this.SyncRDPCost((TreatyInfo)editedTreaty);
				}
				else if (panelId == "lstConsequences")
					this._selectedConsequence = string.IsNullOrEmpty(msgParams[0]) ? new int?() : new int?(int.Parse(msgParams[0]));
				else if (panelId == "lstIncentives")
					this._selectedIncentive = string.IsNullOrEmpty(msgParams[0]) ? new int?() : new int?(int.Parse(msgParams[0]));
			}
			else if (msgType == "button_clicked")
			{
				if (panelId == "btnCancel")
					this._app.UI.CloseDialog((Dialog)this, true);
				if (panelId == "btnDone")
				{
					this._app.GameDatabase.SpendDiplomacyPoints(this._app.GameDatabase.GetPlayerInfo(this._editedTreaty.InitiatingPlayerId), this._app.GameDatabase.GetPlayerFactionID(this._editedTreaty.ReceivingPlayerId), this._app.Game.GetTreatyRdpCost(this._editedTreaty));
					this._app.GameDatabase.DeleteTreatyInfo(this._editedTreaty.ID);
					this._app.GameDatabase.InsertTreaty(this._editedTreaty);
					this._app.UI.CloseDialog((Dialog)this, true);
				}
				else if (panelId == "btnRemoveConsequence")
				{
					if (this._selectedConsequence.HasValue && this._selectedConsequence.Value < this._editedTreaty.Consequences.Count)
					{
						this._editedTreaty.Consequences.RemoveAt(this._selectedConsequence.Value);
						this.SyncConsequences();
					}
				}
				else if (panelId == "btnEditConsequence")
				{
					if (this._selectedConsequence.HasValue && this._selectedConsequence.Value < this._editedTreaty.Consequences.Count)
					{
						TreatyConsequenceInfo consequence = this._editedTreaty.Consequences[this._selectedConsequence.Value];
						this._consequenceDialogId = this.OpenAmountWindow((Dialog)new ConsequenceEditDialog(this._app, ref consequence, this._receivingPlayer.PrimaryColor, "TreatyConsequencePopup"));
					}
				}
				else if (panelId == "btnAddConsequence")
				{
					TreatyConsequenceInfo tci = new TreatyConsequenceInfo();
					tci.TreatyId = this._editedTreaty.ID;
					this._editedTreaty.Consequences.Add(tci);
					this._consequenceDialogId = this.OpenAmountWindow((Dialog)new ConsequenceEditDialog(this._app, ref tci, this._receivingPlayer.PrimaryColor, "TreatyConsequencePopup"));
				}
				else if (panelId == "btnRemoveIncentive")
				{
					if (this._selectedIncentive.HasValue && this._selectedIncentive.Value < this._editedTreaty.Incentives.Count)
					{
						this._editedTreaty.Incentives.RemoveAt(this._selectedIncentive.Value);
						this.SyncIncentives();
					}
				}
				else if (panelId == "btnEditIncentive")
				{
					if (this._selectedIncentive.HasValue && this._selectedIncentive.Value < this._editedTreaty.Incentives.Count)
					{
						TreatyIncentiveInfo incentive = this._editedTreaty.Incentives[this._selectedIncentive.Value];
						this._incentiveDialogId = this.OpenAmountWindow((Dialog)new IncentiveEditDialog(this._app, ref incentive, this._receivingPlayer.PrimaryColor, this.GetMoneyToGive(incentive), "TreatyConsequencePopup"));
					}
				}
				else if (panelId == "btnAddIncentive" && this.GetMoneyToGive(null) >= 1.0)
				{
					TreatyIncentiveInfo tci = new TreatyIncentiveInfo();
					// The only kind on the list.
					tci.Type = IncentiveType.Savings;
					tci.TreatyId = this._editedTreaty.ID;
					this._editedTreaty.Incentives.Add(tci);
					this._incentiveDialogId = this.OpenAmountWindow((Dialog)new IncentiveEditDialog(this._app, ref tci, this._receivingPlayer.PrimaryColor, this.GetMoneyToGive(tci), "TreatyConsequencePopup"));
				}
			}
			else if (msgType == "dialog_closed")
			{
				LimitationTreatyInfo limitation = this._editedTreaty as LimitationTreatyInfo;
				this._app.UI.SetEnabled("txtDuration", true);
				this._app.UI.SetEnabled("txtLimitationValue", limitation != null && TreatyEditDialog.EnableValueList.Contains(limitation.LimitationType));
				if (panelId == this._incentiveDialogId)
					this.SyncIncentives();
				else if (panelId == this._consequenceDialogId)
					this.SyncConsequences();
			}
			else if (msgType == "text_changed")
			{
				// A hidden box keeps the keyboard, so these can come from one the picked type of treaty doesn't have.
				if (panelId == "txtDuration" && this._editedTreaty.Type != TreatyType.Armistice)
				{
					int result = 0;
					if (int.TryParse(msgParams[0], out result))
					{
						this.SetDuration(result);
						if (this._editedTreaty.Duration != result)
							this._app.UI.SetText("txtDuration", this._editedTreaty.Duration.ToString());
					}
				}
				else if (panelId == "txtLimitationValue" && this._editedTreaty.Type == TreatyType.Limitation)
				{
					float result = 0.0f;
					if (float.TryParse(msgParams[0], out result))
					{
						((LimitationTreatyInfo)this._editedTreaty).LimitationAmount = result;
						this.SyncLimitNotes();
					}
				}
			}
			base.OnPanelMessage(panelId, msgType, msgParams);
		}

		public override string[] CloseDialog()
		{
			return new List<string>().ToArray();
		}
	}
}
