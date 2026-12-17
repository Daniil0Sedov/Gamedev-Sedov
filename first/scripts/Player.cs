using Godot;

public partial class Player : CharacterBody2D
{
    [Export] public float Speed = 300f;
    [Export] public float ScreenMargin = 24f;
    public int Health = 100, Shield, Coins, Score;
    public float BoostTime, Invulnerable;
    private AnimatedSprite2D sprite;
    public override void _Ready() { AddToGroup("player"); sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D"); sprite.Play("default"); CollisionLayer = 2; CollisionMask = 5; }
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        BoostTime = Mathf.Max(0, BoostTime-dt); Invulnerable = Mathf.Max(0, Invulnerable-dt);
        Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        Velocity = input * Speed * (BoostTime > 0 ? 1.5f : 1f); MoveAndSlide();
        Position = new Vector2(Mathf.Clamp(Position.X, ScreenMargin, 480-ScreenMargin), Mathf.Clamp(Position.Y, ScreenMargin, 720-ScreenMargin));
        string anim = input == Vector2.Zero ? "default" : input.X != 0 && input.Y < 0 ? "run_up_right" : input.X != 0 && input.Y > 0 ? "run_down_right" : input.X != 0 ? "run" : input.Y < 0 ? "run_up" : "run_down";
        sprite.FlipH = input.X < 0; if (sprite.Animation != anim) sprite.Play(anim);
        sprite.Modulate = Invulnerable > 0 ? new Color(1, 0.5f, 0.5f) : Colors.White;
    }
    public void TakeDamage(int amount)
    {
        if (Invulnerable > 0 || Health <= 0) return;
        int absorbed = Mathf.Min(Shield, amount); Shield -= absorbed; Health = Mathf.Max(0, Health - (amount-absorbed)); Invulnerable = 1f;
    }
}
