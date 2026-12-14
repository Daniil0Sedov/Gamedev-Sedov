using Godot;

public partial class Player : CharacterBody2D
{
    [Export] public float Speed = 300f;
    [Export] public float ScreenMargin = 32f;

    private AnimatedSprite2D _animatedSprite;
    private Vector2 _screenSize;

    public override void _Ready()
    {
        GD.Print("Игрок готов");
        _animatedSprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _screenSize = GetViewportRect().Size;
        _animatedSprite.Play("default");
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector2 input = Input.GetVector(
            "move_left", "move_right",
            "move_up", "move_down");

        Velocity = input * Speed;
        MoveAndSlide();

        // Ограничение движения игрока пределами экрана (Домашка #3)
        Position = new Vector2(
            Mathf.Clamp(Position.X, ScreenMargin, _screenSize.X - ScreenMargin),
            Mathf.Clamp(Position.Y, ScreenMargin, _screenSize.Y - ScreenMargin));

        // 8-направленная анимация + отражение FlipH для левых направлений (Домашка #1 и #2)
        UpdateAnimation(input);
    }

    private void UpdateAnimation(Vector2 input)
    {
        if (input == Vector2.Zero)
        {
            _animatedSprite.FlipH = false;
            if (_animatedSprite.Animation != "default")
                _animatedSprite.Play("default");
            return;
        }

        string anim;
        if (input.X != 0 && input.Y < 0)
        {
            anim = "run_up_right";
            _animatedSprite.FlipH = input.X < 0;
        }
        else if (input.X != 0 && input.Y > 0)
        {
            anim = "run_down_right";
            _animatedSprite.FlipH = input.X < 0;
        }
        else if (input.X != 0)
        {
            anim = "run";
            _animatedSprite.FlipH = input.X < 0;
        }
        else if (input.Y < 0)
        {
            anim = "run_up";
            _animatedSprite.FlipH = false;
        }
        else
        {
            anim = "run_down";
            _animatedSprite.FlipH = false;
        }

        if (_animatedSprite.Animation != anim)
            _animatedSprite.Play(anim);
    }
}
