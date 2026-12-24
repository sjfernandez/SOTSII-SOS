// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.GameStates.CombatState
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.Data;
using Kerberos.Sots.Engine;
using Kerberos.Sots.Framework;
using Kerberos.Sots.PlayerFramework;
using Kerberos.Sots.Strategy;
using System;
using System.Collections.Generic;
using System.IO;

namespace Kerberos.Sots.GameStates
{
	internal class CombatState : CommonCombatState, IKeyBindListener
	{
		private static readonly string UIExitButton = "gameExitButton";
		private const string UITimeButtons = "timeButtons";
		private const string UIPauseButton = "gamePauseButton";
		private const string UIPlayButton = "gamePlayButton";
		private const string UISpeedNormalButton = "gameSpeedNormalButton";
		private const string UISpeedDown4Button = "gameSpeedDown4Button";
		private const string UISpeedDown1Button = "gameSpeedDown1Button";
		private const string UISpeedUp1Button = "gameSpeedUp1Button";
		private const string UISpeedUp4Button = "gameSpeedUp4Button";
		private const string UISpeedMaxButton = "gameSpeedMaxButton";
		private const string UISpeedLabel = "timeSpeed";
		private const string UISpeedTick = "timeTick";
		private const int MaxSpeed = 100; // the engine's own limit

		// The engine doesn't report the battle speed, so follow the key presses it reports.
		private int _speed = 1;
		private bool _paused;
		private bool _timeButtonsChanged;
		private static readonly int[] SpeedTicks = new int[] { 1, 2, 4, 8, 16, 32, 64, 100 }; // speeds that light the dial

		public CombatState(App game)
		  : base(game)
		{
		}

		protected override GameState GetExitState()
		{
			return (GameState)this.App.GetGameState<StarMapState>();
		}

		protected override void UICommChannel_OnPanelMessage(
		  string panelName,
		  string msgType,
		  string[] msgParams)
		{
			if (msgType == "button_clicked" && this.OnTimeButtonClicked(panelName))
				return;
			if (!(msgType == "button_clicked") || !(panelName == CombatState.UIExitButton) || !this.EndCombat())
				return;
			this.App.UI.SetEnabled(CombatState.UIExitButton, false);
		}

		protected override void OnCombatEnding()
		{
			this.App.UI.SetEnabled(CombatState.UIExitButton, false);
		}

		protected override void OnPrepare(GameState prev, object[] stateParams)
		{
			this.SimMode = false;
			base.OnPrepare(prev, stateParams);
			this.App.UI.LoadScreen("Combat");
		}

		protected override void OnEnter()
		{
			base.OnEnter();
			this.App.UI.SetScreen("Combat");
			this.App.UI.SetEnabled(CombatState.UIExitButton, true);
			this.App.HotKeyManager.AddListener((IKeyBindListener)this);
			this.SetUpTimeButtons();
			this.App.UI.SetPropertyInt("gameWeaponsPanel", "combat_input", this.Input.ObjectID);
			this.App.PostEngineMessage((object)InteropMessageID.IMID_ENGINE_COMBAT_CONNECT_UI, (object)this.Combat.ObjectID, (object)"Combat");
			this.SyncPlayerList();
		}

		private bool OnTimeButtonClicked(string panelName)
		{
			HotKeyManager.HotKeyActions action;
			int times = 1;
			switch (panelName)
			{
				case UIPauseButton:
				case UIPlayButton:
					action = HotKeyManager.HotKeyActions.Combat_Pause;
					break;
				case UISpeedNormalButton:
					action = HotKeyManager.HotKeyActions.Combat_ExitAccelTime;
					break;
				case UISpeedDown1Button:
					action = HotKeyManager.HotKeyActions.Combat_DecelTime;
					break;
				case UISpeedDown4Button:
					action = HotKeyManager.HotKeyActions.Combat_DecelTime;
					times = 4;
					break;
				case UISpeedUp1Button:
					action = HotKeyManager.HotKeyActions.Combat_AccelTime;
					break;
				case UISpeedUp4Button:
					action = HotKeyManager.HotKeyActions.Combat_AccelTime;
					times = 4;
					break;
				case UISpeedMaxButton:
					action = HotKeyManager.HotKeyActions.Combat_AccelTime;
					times = CombatState.MaxSpeed - this._speed;
					break;
				default:
					return false;
			}
			bool pressed = this.App.HotKeyManager.PressKey(action, times);
			App.Log.Trace(string.Format("Time button {0} at {1}x: {2}", (object)panelName, (object)this._speed, pressed ? (object)(action.ToString() + " x" + times.ToString()) : (object)"no key pressed"), "combat");
			return true;
		}

		private void SetUpTimeButtons()
		{
			this._speed = 1;
			this._paused = false;
			// The engine only allows speed changes with one human in the battle.
			this.App.UI.SetVisible(CombatState.UITimeButtons, this.Input.EnableTimeScale);
			this.SetUpTimeButton(CombatState.UIPauseButton, "Pause", HotKeyManager.HotKeyActions.Combat_Pause);
			this.SetUpTimeButton(CombatState.UIPlayButton, "Resume", HotKeyManager.HotKeyActions.Combat_Pause);
			this.SetUpTimeButton(CombatState.UISpeedNormalButton, "Back to normal speed", HotKeyManager.HotKeyActions.Combat_ExitAccelTime);
			this.SetUpTimeButton(CombatState.UISpeedDown4Button, "Slow down by 4x", HotKeyManager.HotKeyActions.Combat_DecelTime);
			this.SetUpTimeButton(CombatState.UISpeedDown1Button, "Slow down by 1x", HotKeyManager.HotKeyActions.Combat_DecelTime);
			this.SetUpTimeButton(CombatState.UISpeedUp1Button, "Speed up by 1x", HotKeyManager.HotKeyActions.Combat_AccelTime);
			this.SetUpTimeButton(CombatState.UISpeedUp4Button, "Speed up by 4x", HotKeyManager.HotKeyActions.Combat_AccelTime);
			this.SetUpTimeButton(CombatState.UISpeedMaxButton, "Fastest speed, " + CombatState.MaxSpeed.ToString() + "x", HotKeyManager.HotKeyActions.Combat_AccelTime);
			this.SyncTimeButtons();
		}

		// The buttons work by pressing the player's own keys, so one with no key bound can't work.
		private void SetUpTimeButton(string button, string tooltip, HotKeyManager.HotKeyActions action)
		{
			string key = this.App.HotKeyManager.GetHotKeyText(action);
			this.App.UI.SetEnabled(button, key != null);
			this.App.UI.SetTooltip(button, tooltip + (key != null ? " (key: " + key + ")" : " (no key set)"));
		}

		private void SyncTimeButtons()
		{
			this.App.UI.SetVisible(CombatState.UIPauseButton, !this._paused);
			this.App.UI.SetVisible(CombatState.UIPlayButton, this._paused);
			this.App.UI.SetText(CombatState.UISpeedLabel, this._speed.ToString() + "x");
			for (int index = 0; index < CombatState.SpeedTicks.Length; ++index)
				this.App.UI.SetVisible(CombatState.UISpeedTick + index.ToString(), this._speed >= CombatState.SpeedTicks[index]);
		}

		// Max sends up to 99 key presses at once, so redraw once a frame at most.
		protected override void OnUpdate()
		{
			if (this._timeButtonsChanged)
			{
				this._timeButtonsChanged = false;
				this.SyncTimeButtons();
			}
			base.OnUpdate();
		}

		protected override void OnPauseChanged(bool paused)
		{
			this._paused = paused;
			this._timeButtonsChanged = true;
		}

		public bool OnKeyBindPressed(HotKeyManager.HotKeyActions action, string gamestates)
		{
			if (!this.Input.EnableTimeScale)
				return false;
			switch (action)
			{
				case HotKeyManager.HotKeyActions.Combat_AccelTime:
					this._speed = Math.Min(this._speed + 1, CombatState.MaxSpeed);
					break;
				case HotKeyManager.HotKeyActions.Combat_DecelTime:
					this._speed = Math.Max(this._speed - 1, 1);
					break;
				case HotKeyManager.HotKeyActions.Combat_ExitAccelTime:
					this._speed = 1;
					break;
				default:
					return false;
			}
			this._timeButtonsChanged = true;
			return false;
		}

		protected override void SyncPlayerList()
		{
			this.App.UI.ClearItems("combatPlayers");
			this.App.UI.ClearItems("remainingPlayers");
			List<Player> playerList1 = new List<Player>();
			List<Player> playerList2 = new List<Player>();
			List<Player> playerList3 = new List<Player>();
			foreach (Player player in this._playersInCombat)
			{
				if (player.ID == this.App.LocalPlayer.ID)
				{
					playerList1.Add(player);
				}
				else
				{
					switch (this.GetDiplomacyState(this.App.LocalPlayer.ID, player.ID))
					{
						case DiplomacyState.CEASE_FIRE:
						case DiplomacyState.NON_AGGRESSION:
						case DiplomacyState.NEUTRAL:
							playerList2.Add(player);
							continue;
						case DiplomacyState.WAR:
							playerList3.Add(player);
							continue;
						case DiplomacyState.ALLIED:
						case DiplomacyState.PEACE:
							playerList1.Add(player);
							continue;
						default:
							continue;
					}
				}
			}
			string systemName = this._systemId > 0 ? this.App.GameDatabase.GetStarSystemInfo(this._systemId).Name : App.Localize("@ADMIRAL_LOCATION_DEEP_SPACE");
			// systemName is drawn over the end of battleAt, so both need the same name.
			this.App.UI.SetText("battleAt", (this._systemId > 0 ? "Battle at " : "Battle in ") + systemName);
			this.App.UI.SetText("systemName", systemName);
			foreach (Player player in playerList1)
			{
				if (player.ID != this.App.LocalPlayer.ID)
				{
					this.App.UI.AddItem("remainingPlayers", "", player.ID, "", "smallPlayerCard");
					this.SyncPlayerCard(this.App.UI.GetItemGlobalID("remainingPlayers", "", player.ID, ""), player.ID, true, false);
				}
			}
			if (playerList2.Count > 0)
			{
				foreach (Player player in playerList2)
				{
					this.App.UI.AddItem("remainingPlayers", "", player.ID, "", "smallPlayerCard");
					this.SyncPlayerCard(this.App.UI.GetItemGlobalID("remainingPlayers", "", player.ID, ""), player.ID, false, false);
				}
			}
			if (playerList3.Count > 0)
			{
				foreach (Player player in playerList3)
				{
					this.App.UI.AddItem("combatPlayers", "", player.ID, "", "smallPlayerCard");
					this.SyncPlayerCard(this.App.UI.GetItemGlobalID("combatPlayers", "", player.ID, ""), player.ID, false, false);
				}
				this.App.UI.AddItem("combatPlayers", "", 99999999, "", "smallPlayerCard");
				this.SyncPlayerCard(this.App.UI.GetItemGlobalID("combatPlayers", "", 99999999, ""), 99999999, false, true);
			}
			this.App.UI.AddItem("combatPlayers", "", this.App.LocalPlayer.ID, "", "smallPlayerCard");
			this.SyncPlayerCard(this.App.UI.GetItemGlobalID("combatPlayers", "", this.App.LocalPlayer.ID, ""), this.App.LocalPlayer.ID, false, false);
		}

		protected void SyncPlayerCard(string card, int playerID, bool isally, bool vscard = false)
		{
			if (!vscard)
			{
				PlayerInfo playerInfo = this.App.GameDatabase.GetPlayerInfo(playerID);
				this.App.UI.SetPropertyString(this.App.UI.Path(card, "smallAvatar"), "sprite", Path.GetFileNameWithoutExtension(playerInfo.AvatarAssetPath));
				this.App.UI.SetVisible(this.App.UI.Path(card, "ally"), (isally ? 1 : 0) != 0);
				CombatState.SetPlayerCardOutlineColor(this.App, this.App.UI.Path(card, "bgPlayerColor"), playerInfo.PrimaryColor);
			}
			else
			{
				this.App.UI.SetVisible(this.App.UI.Path(card, "ally"), false);
				this.App.UI.SetVisible(this.App.UI.Path(card, "smallAvatar"), false);
				this.App.UI.SetVisible(this.App.UI.Path(card, "vsText"), true);
				this.App.UI.SetVisible(this.App.UI.Path(card, "bgPlayerColor"), false);
			}
		}

		public static void SetPlayerCardOutlineColor(App game, string panelName, Vector3 color)
		{
			foreach (string str in new List<string>()
	  {
		"BOL1",
		"BOL2",
		"BOL3",
		"BOL4",
		"BOL5",
		"BOL6",
		"BOL7",
		"BOL8",
		"L_Cap",
		"R_Cap",
		"PC_OWNER_S"
	  })
				game.UI.SetPropertyColorNormalized(game.UI.Path(panelName, str), nameof(color), color);
		}

		protected override void OnExit(GameState prev, ExitReason reason)
		{
			this.App.HotKeyManager.RemoveListener((IKeyBindListener)this);
			base.OnExit(prev, reason);
		}

		public override void OnEngineMessage(InteropMessageID messageID, ScriptMessageReader mr)
		{
			if (messageID != InteropMessageID.IMID_SCRIPT_MOVE_ORDER)
			{
				base.OnEngineMessage(messageID, mr);
			}
		}
	}
}
