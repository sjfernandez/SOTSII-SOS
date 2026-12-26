using Kerberos.Sots.Engine;
using Kerberos.Sots.Strategy;
using System.IO;
using System.Linq;

namespace Kerberos.Sots.UI
{
	// Asks what to call a new single player game. Its saves and autosaves use the name, so games that share one replace each other's.
	internal class NewGameNameDialog : GenericTextEntryDialog
	{
		private const int MaxChars = 40;
		private string _nameTakenDialog;

		public NewGameNameDialog(App game)
		  : base(game, App.Localize("@UI_NEWGAME_NAME_TITLE"), App.Localize("@UI_NEWGAME_NAME_TEXT"), NewGameNameDialog.GetUnusedName(game), NewGameNameDialog.MaxChars, 1, true, EditBoxFilterMode.FileName)
		{
		}

		private static string GetUnusedName(App game)
		{
			string first = App.Localize("@DEFAULT_GAME_NAME");
			string name = first;
			for (int number = 2; NewGameNameDialog.IsTaken(game, name); ++number)
				name = first + " " + (object)number;
			return name;
		}

		private static bool IsTaken(App game, string name)
		{
			string[] suffixes = new string[3] { "", " " + App.Localize("@AUTOSAVE_SUFFIX"), " (Precombat)" };
			return suffixes.Any<string>(suffix => File.Exists(Path.Combine(game.SaveDir, name + suffix + ".sots2save")));
		}

		protected override void OnPanelMessage(string panelName, string msgType, string[] msgParams)
		{
			if (msgType == "dialog_closed" && panelName == this._nameTakenDialog)
			{
				if (bool.Parse(msgParams[0]))
					base.Confirm();
			}
			else
				base.OnPanelMessage(panelName, msgType, msgParams);
		}

		public override void Confirm()
		{
			string name = this._enteredText;
			foreach (char letter in Path.GetInvalidFileNameChars())
				name = name.Replace(letter, '_');
			this._enteredText = GameSession.GetPlainSaveName(name).Trim();
			if (NewGameNameDialog.IsTaken(this._app, this._enteredText))
				this._nameTakenDialog = this._app.UI.CreateDialog((Dialog)new GenericQuestionDialog(this._app, App.Localize("@UI_NEWGAME_NAME_TAKEN_TITLE"), string.Format(App.Localize("@UI_NEWGAME_NAME_TAKEN_TEXT"), (object)this._enteredText), "dialogGenericQuestion"), null);
			else
				base.Confirm();
		}
	}
}
