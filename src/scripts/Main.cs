using Godot;
using System.Collections.Generic;

namespace SpaceInvadersGodot;

public partial class Main : Node2D
{
	// ── Grid configuration ───────────────────────────────────────────────────
	private const int   EnemyCols       = 5;
	private const int   EnemyRows       = 3;
	private const float EnemySpacingX   = 90f;
	private const float EnemySpacingY   = 62f;
	private const float EnemyStartX     = 95f;
	private const float EnemyStartY     = 70f;
	private const float EnemyMoveStep   = 22f;
	private const float EnemyDropStep   = 24f;
	private const float ScreenW         = 640f;
	private const float ScreenH         = 480f;

	// ── State ────────────────────────────────────────────────────────────────
	private int  _score       = 0;
	private int  _lives       = 3;
	private bool _gameOver    = false;

	// ── Enemy movement ───────────────────────────────────────────────────────
	private float _moveTimer    = 0f;
	private float _moveInterval = 1.0f;   // shrinks as enemies die
	private int   _enemyDir     = 1;      // 1=right, -1=left
	private bool  _dropPending  = false;

	// ── Enemy shooting ───────────────────────────────────────────────────────
	private float _shootTimer    = 0f;
	private float _shootInterval = 2.2f;

	// ── Scene references ─────────────────────────────────────────────────────
	private PackedScene _playerScene  = null!;
	private PackedScene _enemyScene   = null!;
	private PackedScene _bulletScene  = null!;

	private Player          _player        = null!;
	private Node2D          _enemyContainer = null!;
	private Node2D          _bulletContainer = null!;
	private Label           _scoreLabel    = null!;
	private Label           _livesLabel    = null!;
	private Label           _messageLabel  = null!;

	private readonly List<Enemy> _enemies = new();

	// ────────────────────────────────────────────────────────────────────────
	public override void _Ready()
	{
		_playerScene  = GD.Load<PackedScene>("res://scenes/Player.tscn");
		_enemyScene   = GD.Load<PackedScene>("res://scenes/Enemy.tscn");
		_bulletScene  = GD.Load<PackedScene>("res://scenes/Bullet.tscn");

		_enemyContainer  = GetNode<Node2D>("Enemies");
		_bulletContainer = GetNode<Node2D>("Bullets");
		_scoreLabel      = GetNode<Label>("UI/ScoreLabel");
		_livesLabel      = GetNode<Label>("UI/LivesLabel");
		_messageLabel    = GetNode<Label>("UI/MessageLabel");

		SpawnPlayer();
		SpawnEnemies();
		UpdateUI();
	}

	// ── Spawning ─────────────────────────────────────────────────────────────
	private void SpawnPlayer()
	{
		_player = _playerScene.Instantiate<Player>();
		_player.Position     = new Vector2(ScreenW / 2f, ScreenH - 52f);
		_player.BulletScene  = _bulletScene;
		_player.BulletParent = _bulletContainer;
		_player.PlayerHit   += OnPlayerHit;
		AddChild(_player);
	}

	private void SpawnEnemies()
	{
		_enemies.Clear();
		for (int row = 0; row < EnemyRows; row++)
		{
			for (int col = 0; col < EnemyCols; col++)
			{
				var enemy = _enemyScene.Instantiate<Enemy>();
				enemy.Position  = new Vector2(
					EnemyStartX + col * EnemySpacingX,
					EnemyStartY + row * EnemySpacingY);
				enemy.Destroyed += OnEnemyDestroyed;
				_enemyContainer.AddChild(enemy);
				_enemies.Add(enemy);
			}
		}
	}

	// ── Game-loop ─────────────────────────────────────────────────────────────
	public override void _Process(double delta)
	{
		if (_gameOver)
		{
			if (Input.IsKeyPressed(Key.R))
				GetTree().ReloadCurrentScene();
			return;
		}

		MoveEnemies(delta);
		EnemyShoot(delta);
		CheckInvasion();
	}

	private void MoveEnemies(double delta)
	{
		if (_enemies.Count == 0) return;

		_moveTimer += (float)delta;
		if (_moveTimer < _moveInterval) return;
		_moveTimer = 0f;

		// Speed increases as fewer enemies remain
		float ratio = _enemies.Count / (float)(EnemyCols * EnemyRows);
		_moveInterval = Mathf.Lerp(0.18f, 1.0f, ratio);

		if (_dropPending)
		{
			foreach (var e in _enemies)
				e.Position += new Vector2(0, EnemyDropStep);
			_dropPending = false;
			return;
		}

		float dx = EnemyMoveStep * _enemyDir;
		bool  hitWall = false;

		foreach (var e in _enemies)
		{
			float nx = e.Position.X + dx;
			if (nx < 28f || nx > ScreenW - 28f) { hitWall = true; break; }
		}

		if (hitWall)
		{
			_enemyDir    *= -1;
			_dropPending  = true;
		}
		else
		{
			foreach (var e in _enemies)
				e.Position += new Vector2(dx, 0);
		}
	}

	private void EnemyShoot(double delta)
	{
		if (_enemies.Count == 0) return;

		_shootTimer += (float)delta;
		if (_shootTimer < _shootInterval) return;
		_shootTimer    = 0f;
		_shootInterval = (float)GD.RandRange(1.0, 3.0);

		int   idx     = (int)GD.RandRange(0, _enemies.Count - 1);
		var   shooter = _enemies[idx];

		var bullet = _bulletScene.Instantiate<Bullet>();
		bullet.IsEnemyBullet   = true;
		bullet.GlobalPosition  = shooter.GlobalPosition + new Vector2(0, 18f);
		_bulletContainer.AddChild(bullet);
	}

	private void CheckInvasion()
	{
		foreach (var e in _enemies)
		{
			if (e.Position.Y > ScreenH - 90f)
			{
				TriggerGameOver();
				return;
			}
		}
	}

	// ── Event handlers ────────────────────────────────────────────────────────
	private void OnEnemyDestroyed(Enemy enemy)
	{
		_enemies.Remove(enemy);
		_score += 10;
		UpdateUI();

		if (_enemies.Count == 0)
			TriggerWin();
	}

	private void OnPlayerHit()
	{
		_lives--;
		UpdateUI();
		if (_lives <= 0)
			TriggerGameOver();
	}

	// ── End states ────────────────────────────────────────────────────────────
	private void TriggerWin()
	{
		_gameOver = true;
		_messageLabel.Text    = $"YOU WIN!\nScore: {_score}\n\nPress R to play again";
		_messageLabel.Visible = true;
	}

	private void TriggerGameOver()
	{
		_gameOver = true;
		_messageLabel.Text    = $"GAME OVER\nScore: {_score}\n\nPress R to play again";
		_messageLabel.Visible = true;
	}

	private void UpdateUI()
	{
		_scoreLabel.Text = $"Score: {_score}";
		_livesLabel.Text = $"Lives: {_lives}";
	}
}
