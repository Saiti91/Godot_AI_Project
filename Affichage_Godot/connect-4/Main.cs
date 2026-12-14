using Godot;
using Connect4.Core;

/// <summary>
/// Relie le Game (Core) aux nœuds de la scène.
/// Trois écrans dans la même scène : le menu de départ, la partie, et l'écran de fin (par-dessus la partie).
/// Les nœuds affichent ; ce script crée les cases, écoute les signaux et met à jour l'affichage.
/// </summary>
public partial class Main : Control
{
	// ---- La partie (assignées dans l'Inspecteur) ----
	[Export] public PackedScene CellScene;
	[Export] public GridContainer Grid;
	[Export] public Label Status;
	[Export] public Button Replay;
	[Export] public Button BackToMenu;

	// ---- Menu de départ ----
	[Export] public Control StartMenu;
	[Export] public Button PlayAiButton;
	[Export] public Button PlayTwoButton;
	[Export] public Button QuitButton;
	[Export] public Label MenuInfo;
	[Export] public OptionButton StarterOption;

	// ---- Écran de fin ----
	[Export] public Control EndMenu;
	[Export] public Label EndText;
	[Export] public Button EndReplay;
	[Export] public Button EndMenuButton;
	[Export] public Button EndQuit;

	// ---- Réglages ----
	[Export] public string ModelPath = "res://models/connect4_7x6.txt";
	[Export] public float AiDelay = 0.5f;
	[Export] public float EndScreenDelay = 0.8f;
	[Export] public Color EmptyColor = new Color("1d2229");
	[Export] public Color RedColor = new Color("e35d6a");
	[Export] public Color YellowColor = new Color("f5c84c");

	private const int Columns = 7;
	private const int Rows = 6;

	private Game _game;
	private bool _againstAi;
	private readonly Button[,] _cells = new Button[Columns, Rows];
	private bool _aiIsThinking;
	private int _generation;    // change à chaque nouvelle partie : une attente d'une ancienne partie est ignorée

	public override void _Ready()
	{
		Grid.Columns = Columns;
		CreateCells();

		// Les choix de la liste « Qui commence ? » (contre l'IA)
		StarterOption.Clear();
		StarterOption.AddItem("Moi", 0);
		StarterOption.AddItem("L'IA", 1);
		StarterOption.Select(0);

		// Signaux : chaque bouton appelle une méthode
		PlayAiButton.Pressed += () => StartGame(true);
		PlayTwoButton.Pressed += () => StartGame(false);
		QuitButton.Pressed += Quit;

		Replay.Pressed += RestartGame;
		BackToMenu.Pressed += ShowStartMenu;

		EndReplay.Pressed += RestartGame;
		EndMenuButton.Pressed += ShowStartMenu;
		EndQuit.Pressed += Quit;

		ShowStartMenu();
	}

	// ================= Les écrans =================

	private void ShowStartMenu()
	{
		_generation++;          // annule un coup d'IA ou un écran de fin en attente
		_aiIsThinking = false;
		EndMenu.Visible = false;
		StartMenu.Visible = true;
	}

	private void StartGame(bool againstAi)
	{
		try
		{
			if (againstAi)
			{
				// Celui qui commence joue Rouge (Player1)
				CellPlayer aiPlayer;
				if (StarterOption.Selected == 1)
				{
					aiPlayer = CellPlayer.Player1;      // l'IA commence
				}
				else
				{
					aiPlayer = CellPlayer.Player2;      // le joueur commence
				}

				string path = ProjectSettings.GlobalizePath(ModelPath);
				_game = new Game(Columns, Rows, aiPlayer: aiPlayer, trainAi: false, modelPath: path);
			}
			else
			{
				_game = new Game(Columns, Rows);
			}
		}
		catch (System.Exception e)
		{
			// Modèle absent ou incompatible : on reste sur le menu et on l'explique
			MenuInfo.Text = "Impossible de lancer la partie : " + e.Message;
			GD.PrintErr(e.Message);
			return;
		}

		_againstAi = againstAi;
		MenuInfo.Text = "";
		StartMenu.Visible = false;
		EndMenu.Visible = false;
		_generation++;
		_aiIsThinking = false;
		StartRound();
	}

	// Rejouer : même mode, plateau vidé (le modèle de l'IA n'est pas rechargé)
	private void RestartGame()
	{
		if (_game == null)
		{
			return;
		}

		_generation++;
		_aiIsThinking = false;
		_game.Reset();
		EndMenu.Visible = false;
		StartRound();
	}

	// Début d'une manche : on affiche le plateau vide, et l'IA joue tout de suite si c'est elle qui commence
	private void StartRound()
	{
		Refresh();
		if (_game.IsAiTurn)
		{
			PlayAiAfterDelay();
		}
	}

	private void Quit()
	{
		GetTree().Quit();
	}

	// Laisse voir le dernier coup, puis affiche l'écran de fin
	private async void ShowEndMenuAfterDelay()
	{
		int generation = _generation;
		await ToSignal(GetTree().CreateTimer(EndScreenDelay), SceneTreeTimer.SignalName.Timeout);
		if (generation != _generation)
		{
			return;
		}

		EndText.Text = ResultText();
		EndMenu.Visible = true;
	}

	// ================= Le plateau =================

	// Instancie 42 fois la scène cell.tscn dans la grille
	private void CreateCells()
	{
		// Le GridContainer se remplit ligne par ligne, de HAUT en BAS.
		// Dans le Core, la ligne 0 est EN BAS : on commence donc par la ligne du haut.
		for (int row = Rows - 1; row >= 0; row--)
		{
			for (int column = 0; column < Columns; column++)
			{
				Button cell = CellScene.Instantiate<Button>();
				int clickedColumn = column;                       // copie pour la fonction ci-dessous
				cell.Pressed += () => OnColumnClicked(clickedColumn);
				Grid.AddChild(cell);
				_cells[column, row] = cell;
			}
		}
	}

	// Une case a été cliquée : on joue dans sa colonne
	private void OnColumnClicked(int column)
	{
		if (_game == null || _aiIsThinking || _game.State != GameState.InProgress)
		{
			return;
		}

		if (_game.Play(column) != MoveResult.Ok)
		{
			return;     // colonne pleine : on ignore le clic
		}

		AfterMove();
	}

	// Attend un peu, puis fait jouer l'IA
	private async void PlayAiAfterDelay()
	{
		int generation = _generation;
		_aiIsThinking = true;
		Refresh();

		await ToSignal(GetTree().CreateTimer(AiDelay), SceneTreeTimer.SignalName.Timeout);
		if (generation != _generation)
		{
			return;     // la partie a été relancée ou quittée entre-temps
		}

		_aiIsThinking = false;
		_game.PlayAiTurn();
		AfterMove();
	}

	// Après chaque coup (humain ou IA) : affichage, animation, puis la suite
	private void AfterMove()
	{
		Refresh();
		AnimateLastMove();

		if (_game.State != GameState.InProgress)
		{
			ShowEndMenuAfterDelay();
		}
		else if (_game.IsAiTurn)
		{
			PlayAiAfterDelay();
		}
	}

	// Met à jour la couleur de chaque case et le texte
	private void Refresh()
	{
		IReadOnlyBoard board = _game.Board;
		for (int column = 0; column < Columns; column++)
		{
			for (int row = 0; row < Rows; row++)
			{
				_cells[column, row].SelfModulate = CellColor(board.GetCellContent(column, row));
			}
		}

		if (_game.State != GameState.InProgress)
		{
			Status.Text = ResultText();
		}
		else if (_aiIsThinking)
		{
			Status.Text = "L'IA réfléchit…";
		}
		else if (_againstAi)
		{
			Status.Text = "À toi de jouer";
		}
		else
		{
			Status.Text = "Tour de " + ColorName(_game.CurrentPlayer);
		}
	}

	// Petite animation : le dernier jeton « apparaît » en grossissant
	private void AnimateLastMove()
	{
		if (!_game.LastMove.HasValue)
		{
			return;
		}

		Button cell = _cells[_game.LastMove.Value.Column, _game.LastMove.Value.Row];
		cell.PivotOffset = cell.Size / 2;
		cell.Scale = new Vector2(0.3f, 0.3f);

		Tween tween = CreateTween();
		tween.TweenProperty(cell, "scale", Vector2.One, 0.25)
			 .SetTrans(Tween.TransitionType.Back)
			 .SetEase(Tween.EaseType.Out);
	}

	private Color CellColor(CellPlayer cell)
	{
		if (cell == CellPlayer.Player1)
		{
			return RedColor;
		}

		if (cell == CellPlayer.Player2)
		{
			return YellowColor;
		}

		return EmptyColor;
	}

	// Le texte de fin de partie
	private string ResultText()
	{
		if (_game.State == GameState.Draw)
		{
			return "Match nul !";
		}

		if (_againstAi)
		{
			if (_game.Winner == _game.AiPlayer)
			{
				return "L'IA a gagné !";
			}

			return "Tu as gagné !";
		}

		return ColorName(_game.Winner) + " gagne !";
	}

	private static string ColorName(CellPlayer player)
	{
		if (player == CellPlayer.Player1)
		{
			return "Rouge";
		}

		return "Jaune";
	}
}
