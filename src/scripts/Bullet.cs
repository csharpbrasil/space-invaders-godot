using Godot;

namespace SpaceInvadersGodot;

public partial class Bullet : Area2D
{
	public bool IsEnemyBullet { get; set; } = false;

	private const float Speed = 520f;
	private const float ScreenMargin = 40f;

	public override void _Ready()
	{
		GetNode<Sprite2D>("Sprite2D").Texture =
			GD.Load<Texture2D>("res://assets/sprites/bullet.png");

		AreaEntered  += OnAreaEntered;
		BodyEntered  += OnBodyEntered;

		if (IsEnemyBullet)
			Modulate = new Color(1f, 0.3f, 0.3f); // red tint for enemy bullets
	}

	public override void _Process(double delta)
	{
		float dir = IsEnemyBullet ? 1f : -1f;
		Position += new Vector2(0, dir * Speed * (float)delta);

		// Destroy when off-screen
		if (Position.Y < -ScreenMargin || Position.Y > 480f + ScreenMargin)
			QueueFree();
	}

	private void OnAreaEntered(Area2D area)
	{
		if (!IsEnemyBullet && area.IsInGroup("enemies"))
		{
			if (area is Enemy enemy)
				enemy.Die();
			QueueFree();
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (IsEnemyBullet && body.IsInGroup("player"))
		{
			if (body is Player player)
				player.TakeHit();
			QueueFree();
		}
	}
}
