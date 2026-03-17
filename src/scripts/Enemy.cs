using Godot;
using System;

namespace SpaceInvadersGodot;

public partial class Enemy : Area2D
{
	public event Action<Enemy>? Destroyed;

	private AudioStreamPlayer? _audio;

	public override void _Ready()
	{
		AddToGroup("enemies");

		GetNode<Sprite2D>("Sprite2D").Texture =
			GD.Load<Texture2D>("res://assets/sprites/enemy.png");

		_audio = GetNode<AudioStreamPlayer>("ExplosionAudio");
		_audio.Stream = GD.Load<AudioStream>("res://assets/sounds/explosion.wav");
		_audio.VolumeDb = -4f;
	}

	public void Die()
	{
		// Play explosion sound on a temporary node so it outlives this node
		var audioPlayer = new AudioStreamPlayer();
		audioPlayer.Stream = _audio?.Stream;
		audioPlayer.VolumeDb = -4f;
		GetParent()?.AddChild(audioPlayer);
		audioPlayer.Play();
		audioPlayer.Finished += audioPlayer.QueueFree;

		Destroyed?.Invoke(this);
		QueueFree();
	}
}
