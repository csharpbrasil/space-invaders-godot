using Godot;
using System;

namespace SpaceInvadersGodot;

public partial class Player : CharacterBody2D
{
    public event Action? PlayerHit;

    [Export] public float Speed       = 320f;
    [Export] public float ShootCooldown = 0.45f;

    public PackedScene? BulletScene { get; set; }
    public Node?        BulletParent { get; set; }

    private const float LeftBound  = 28f;
    private const float RightBound = 612f;

    private float         _shootTimer   = 0f;
    private bool          _invincible   = false;
    private AudioStreamPlayer? _shootAudio;
    private Marker2D?     _bulletSpawn;
    private Timer?        _invTimer;
    private Sprite2D?     _sprite;

    public override void _Ready()
    {
        AddToGroup("player");

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _sprite.Texture = GD.Load<Texture2D>("res://assets/sprites/player.png");

        _shootAudio = GetNode<AudioStreamPlayer>("ShootAudio");
        _shootAudio.Stream   = GD.Load<AudioStream>("res://assets/sounds/shoot.wav");
        _shootAudio.VolumeDb = -6f;

        _bulletSpawn = GetNode<Marker2D>("BulletSpawn");

        _invTimer = GetNode<Timer>("InvincibilityTimer");
        _invTimer.Timeout += () => {
            _invincible = false;
            _sprite!.Modulate = Colors.White;
        };
    }

    public override void _Process(double delta)
    {
        _shootTimer -= (float)delta;

        // Horizontal movement
        float dir = 0f;
        if (Input.IsKeyPressed(Key.Left)  || Input.IsKeyPressed(Key.A)) dir -= 1f;
        if (Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.D)) dir += 1f;

        Vector2 vel = new Vector2(dir * Speed, 0f);
        Velocity = vel;
        MoveAndSlide();

        // Clamp to screen
        Position = new Vector2(
            Mathf.Clamp(Position.X, LeftBound, RightBound),
            Position.Y);

        // Shoot
        if (Input.IsKeyPressed(Key.Space) && _shootTimer <= 0f)
            Shoot();
    }

    private void Shoot()
    {
        if (BulletScene == null || BulletParent == null) return;

        _shootTimer = ShootCooldown;
        _shootAudio?.Play();

        var bullet = BulletScene.Instantiate<Bullet>();
        bullet.IsEnemyBullet = false;
        bullet.GlobalPosition = _bulletSpawn!.GlobalPosition;
        BulletParent.AddChild(bullet);
    }

    public void TakeHit()
    {
        if (_invincible) return;
        _invincible = true;
        _sprite!.Modulate = new Color(1f, 0.3f, 0.3f, 0.6f);
        _invTimer!.Start();
        PlayerHit?.Invoke();
    }
}
