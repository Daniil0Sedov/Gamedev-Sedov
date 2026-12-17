using Godot;
using System;

public partial class Game : Node2D
{
    private enum GameState { Menu, Playing, Paused, GameOver }
    private GameState state;
    private Player player;
    private CanvasLayer ui;
    private Label stats;
    private Node2D world;
    private double enemyClock;
    private CharacterBody2D patrol;
    private Vector2 patrolStart;
    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; ShowMenu(); }
    private void Clear() { GetTree().Paused = false; foreach (Node n in GetChildren()) { RemoveChild(n); n.QueueFree(); } }
    private void ShowMenu()
    {
        Clear(); state = GameState.Menu; ui = new CanvasLayer(); AddChild(ui);
        var box = Panel("ПОДЗЕМЕЛЬЕ", 200); Button(box, "Играть", StartGame); Button(box, "Выход", () => GetTree().Quit());
    }
    private VBoxContainer Panel(string title, float top)
    {
        var box = new VBoxContainer { Position = new Vector2(65, top), Size = new Vector2(350, 300), Alignment = BoxContainer.AlignmentMode.Center };
        ui.AddChild(box); var label = new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center }; label.AddThemeFontSizeOverride("font_size", 30); box.AddChild(label); return box;
    }
    private void Button(VBoxContainer box, string text, Action action) { var b = new Button { Text = text, CustomMinimumSize = new Vector2(220, 48) }; box.AddChild(b); b.Pressed += action; }
    private ColorRect Rect(Vector2 pos, Vector2 size, Color color) => new ColorRect { Position = pos, Size = size, Color = color, MouseFilter = Control.MouseFilterEnum.Ignore };
    private void StartGame()
    {
        Clear(); state = GameState.Playing; world = new Node2D { ProcessMode = ProcessModeEnum.Pausable }; AddChild(world);
        world.AddChild(Rect(Vector2.Zero, new Vector2(480,720), new Color("273a46")));
        player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<Player>(); player.Position = new Vector2(240,600); world.AddChild(player);
        Wall(new Vector2(130,350), new Vector2(110,28)); Wall(new Vector2(350,460), new Vector2(110,28)); Wall(new Vector2(240,170), new Vector2(120,28));
        Hazard(new Vector2(100,500), "spikes"); Hazard(new Vector2(365,270), "acid");
        Pickup(new Vector2(80,210), "coin"); Pickup(new Vector2(400,570), "coin"); Pickup(new Vector2(210,280), "heal"); Pickup(new Vector2(340,370), "shield"); Pickup(new Vector2(70,400), "speed");
        Enemy(new Vector2(400,150), false); Enemy(new Vector2(120,270), true);
        ui = new CanvasLayer(); AddChild(ui); stats = new Label { Position = new Vector2(10, 10) }; stats.AddThemeFontSizeOverride("font_size", 18); ui.AddChild(stats);
        var pause = new Button { Text = "Пауза", Position = new Vector2(370, 10), Size = new Vector2(100, 36) }; ui.AddChild(pause); pause.Pressed += TogglePause;
        Touch("◀", "move_left", new Vector2(15,650)); Touch("▶", "move_right", new Vector2(110,650)); Touch("▲", "move_up", new Vector2(365,610)); Touch("▼", "move_down", new Vector2(365,670));
    }
    private void Touch(string text, string action, Vector2 pos)
    {
        var b = new Button { Text = text, Position = pos, Size = new Vector2(70,50), Modulate = new Color(1,1,1,0.6f) }; ui.AddChild(b); b.ButtonDown += () => Input.ActionPress(action); b.ButtonUp += () => Input.ActionRelease(action);
    }
    private void Art(Node parent, string name, Vector2 size)
    {
        var sprite = new Sprite2D { Texture = GD.Load<Texture2D>($"res://assets/world/{name}.png"), TextureFilter = CanvasItem.TextureFilterEnum.Nearest, Scale = size / 64f };
        parent.AddChild(sprite);
    }
    private void Wall(Vector2 pos, Vector2 size)
    {
        var body = new StaticBody2D { Position = pos, CollisionLayer = 1, CollisionMask = 0 }; world.AddChild(body); body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = size } }); Art(body, "chest", size);
    }
    private Area2D Area(Vector2 pos, Color color, float radius)
    {
        var area = new Area2D { Position = pos, CollisionLayer = 0, CollisionMask = 2 }; world.AddChild(area); area.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = radius } }); return area;
    }
    private void Hazard(Vector2 pos, string type)
    {
        var a = Area(pos, type == "acid" ? new Color("80dc49") : new Color("bc5555"), 18); Art(a, type, new Vector2(48,48)); a.BodyEntered += body => { if (body is Player p) { p.TakeDamage(type == "acid" ? 5 : 20); if (type == "acid") a.QueueFree(); } };
    }
    private void Pickup(Vector2 pos, string type)
    {
        var color = type == "coin" ? Colors.Gold : type == "heal" ? Colors.Red : type == "shield" ? Colors.DeepSkyBlue : Colors.MediumPurple;
        var a = Area(pos, color, 12); Art(a, type, new Vector2(40,40)); var tween = CreateTween().SetLoops(); tween.TweenProperty(a, "position:y", pos.Y-8, 0.7); tween.TweenProperty(a, "position:y", pos.Y, 0.7);
        a.BodyEntered += body => { if (body is not Player p || !a.Monitoring) return; a.SetDeferred("monitoring", false); switch(type) { case "coin": p.Coins++; p.Score += 10; break; case "heal": p.Health = Mathf.Min(100,p.Health+25); break; case "shield": p.Shield = Mathf.Min(100,p.Shield+25); break; case "speed": p.BoostTime = 5; break; } var fade = CreateTween(); fade.TweenProperty(a, "modulate:a", 0, 0.2); fade.TweenCallback(Callable.From(a.QueueFree)); };
    }
    private void Enemy(Vector2 pos, bool moves)
    {
        var e = new CharacterBody2D { Position = pos, CollisionLayer = 4, CollisionMask = 1 }; world.AddChild(e); e.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 16 } }); Art(e, "enemy", new Vector2(54,54));
        var area = new Area2D { CollisionLayer = 0, CollisionMask = 2 }; e.AddChild(area); area.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 35 } }); area.BodyEntered += body => { if(body is Player p) p.TakeDamage(15); };
        if (moves) { patrol = e; patrolStart = pos; }
    }
    private void TogglePause()
    {
        if (state != GameState.Playing && state != GameState.Paused) return;
        if (state == GameState.Playing) { state = GameState.Paused; GetTree().Paused = true; var box = Panel("Пауза", 250); box.Name = "PausePanel"; Button(box, "Продолжить", TogglePause); }
        else { GetTree().Paused = false; state = GameState.Playing; ui.GetNode("PausePanel").QueueFree(); }
    }
    public override void _Process(double delta)
    {
        if (state != GameState.Playing) return;
        enemyClock += delta; if (IsInstanceValid(patrol)) patrol.Position = patrolStart + new Vector2((float)Math.Sin(enemyClock*1.4)*65, 0);
        stats.Text = $"HP {player.Health}   Щит {player.Shield}\nМонеты {player.Coins}   Счёт {player.Score}\nСкорость {player.BoostTime:0.0} с";
        if (player.Health <= 0) { int score = player.Score, coins = player.Coins; Clear(); state = GameState.GameOver; ui = new CanvasLayer(); AddChild(ui); var box = Panel($"Игра окончена\nСчёт: {score}\nМонеты: {coins}", 200); Button(box, "Заново", StartGame); Button(box, "Меню", ShowMenu); }
    }
}

