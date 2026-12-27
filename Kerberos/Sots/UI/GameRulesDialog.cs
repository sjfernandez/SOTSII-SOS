using System.Collections.Generic;

namespace Kerberos.Sots.UI
{
	// Lets the player turn off changes this mod makes to how the game plays. Chosen on the game setup screen and kept in the save.
	internal class GameRulesDialog : Dialog
	{
		private const string AIPeaceList = "gameRulesAIPeace";
		private const string OKButton = "gameRulesOK";
		private const string ResetButton = "gameRulesReset";
		private bool _aiPeace;

		public GameRulesDialog(App game, bool aiPeace, string template = "dialogGameRules")
		  : base(game, template)
		{
			this._aiPeace = aiPeace;
		}

		public override void Initialize()
		{
			this._app.UI.ClearItems(GameRulesDialog.AIPeaceList);
			this._app.UI.AddItem(GameRulesDialog.AIPeaceList, string.Empty, 0, App.Localize("@UI_OPTIONS_DIALOG_NO"));
			this._app.UI.AddItem(GameRulesDialog.AIPeaceList, string.Empty, 1, App.Localize("@UI_OPTIONS_DIALOG_YES"));
			this._app.UI.SetSelection(GameRulesDialog.AIPeaceList, this._aiPeace ? 1 : 0);
		}

		protected override void OnPanelMessage(string panelName, string msgType, string[] msgParams)
		{
			if (msgType == "list_sel_changed" && panelName == GameRulesDialog.AIPeaceList)
				this._aiPeace = int.Parse(msgParams[0]) > 0;
			else if (msgType == "button_clicked" && panelName == GameRulesDialog.ResetButton)
			{
				this._aiPeace = true;
				this._app.UI.SetSelection(GameRulesDialog.AIPeaceList, 1);
			}
			else if (msgType == "button_clicked" && panelName == GameRulesDialog.OKButton)
				this._app.UI.CloseDialog((Dialog)this, true);
		}

		public override string[] CloseDialog()
		{
			return new List<string>()
			{
				this._aiPeace.ToString()
			}.ToArray();
		}
	}
}
