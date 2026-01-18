using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace GP1Final;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;
    private SpriteFont _font;

    private const int TileSize = 30;
    private const int GridWidth = 30;
    private const int GridHeight = 18;
    private const int UIHeight = 60;

    private static readonly float[] SpeedByDifficulty = { 0.15f, 0.1f, 0.06f };
    private static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };

    private enum GameState { Menu, Playing, GameOver }
    private GameState _state = GameState.Menu;
    private int _menuIndex = 0;
    private int _difficulty = 1;

    private List<Point> _snake;
    private Point _direction;
    private Point _food;
    private float _moveTimer;
    private float _moveDelay;
    private KeyboardState _prevKeyboard;
    private int _score;

    private Point? _bonusFood;
    private float _bonusTimer;
    private const float BonusDuration = 5f;
    private float _bonusSpawnTimer;
    private float _blinkTimer;

    private int _highScore;
    private string _highScoreDate;
    private const string ScoreFile = "highscore.json";

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = GridWidth * TileSize;
        _graphics.PreferredBackBufferHeight = UIHeight + GridHeight * TileSize;
        _graphics.ApplyChanges();

        LoadHighScore();
        base.Initialize();
    }

    private void LoadHighScore()
    {
        try
        {
            if (File.Exists(ScoreFile))
            {
                var json = File.ReadAllText(ScoreFile);
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
                _highScore = data["score"].GetInt32();
                _highScoreDate = data["date"].GetString() ?? "";
            }
        }
        catch { }
    }

    private void SaveHighScore()
    {
        if (_score > _highScore)
        {
            _highScore = _score;
            _highScoreDate = DateTime.Now.ToString("dd.MM.yyyy");
            var data = new { score = _highScore, date = _highScoreDate };
            File.WriteAllText(ScoreFile, JsonSerializer.Serialize(data));
        }
    }

    private void StartNewGame()
    {
        int startX = GridWidth / 2;
        int startY = GridHeight / 2;
        _snake = new List<Point>
        {
            new Point(startX, startY),
            new Point(startX - 1, startY)
        };
        _direction = new Point(1, 0);
        _moveTimer = 0;
        _moveDelay = SpeedByDifficulty[_difficulty];
        _score = 0;
        _bonusFood = null;
        _bonusTimer = 0;
        _bonusSpawnTimer = 0;
        _blinkTimer = 0;
        _state = GameState.Playing;
        SpawnFood();
    }

    private void SpawnFood()
    {
        var random = new System.Random();
        do
        {
            _food = new Point(random.Next(GridWidth), random.Next(GridHeight));
        } while (_snake.Contains(_food) || _food == _bonusFood);
    }

    private void SpawnBonusFood()
    {
        var random = new System.Random();
        Point bonus;
        do
        {
            bonus = new Point(random.Next(GridWidth), random.Next(GridHeight));
        } while (_snake.Contains(bonus) || bonus == _food);
        _bonusFood = bonus;
        _bonusTimer = 0;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _font = Content.Load<SpriteFont>("Font");
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();

        if (_state == GameState.Menu)
            UpdateMenu(keyboard);
        else if (_state == GameState.Playing)
            UpdateGame(gameTime, keyboard);
        else if (_state == GameState.GameOver)
            UpdateGameOver(keyboard);

        _prevKeyboard = keyboard;
        base.Update(gameTime);
    }

    private void UpdateMenu(KeyboardState keyboard)
    {
        if (IsKeyPressed(keyboard, Keys.Up) || IsKeyPressed(keyboard, Keys.W))
            _menuIndex = (_menuIndex + 2) % 3;
        else if (IsKeyPressed(keyboard, Keys.Down) || IsKeyPressed(keyboard, Keys.S))
            _menuIndex = (_menuIndex + 1) % 3;
        else if (IsKeyPressed(keyboard, Keys.Enter) || IsKeyPressed(keyboard, Keys.Space))
        {
            if (_menuIndex == 0) StartNewGame();
            else if (_menuIndex == 1) _difficulty = (_difficulty + 1) % 3;
            else if (_menuIndex == 2) Exit();
        }
        else if (IsKeyPressed(keyboard, Keys.Right) || IsKeyPressed(keyboard, Keys.D))
        {
            if (_menuIndex == 1 && _difficulty < 2) _difficulty++;
        }
        else if (IsKeyPressed(keyboard, Keys.Left) || IsKeyPressed(keyboard, Keys.A))
        {
            if (_menuIndex == 1 && _difficulty > 0) _difficulty--;
        }
    }

    private void UpdateGame(GameTime gameTime, KeyboardState keyboard)
    {
        if (keyboard.IsKeyDown(Keys.Escape))
        {
            _state = GameState.Menu;
            return;
        }

        if ((keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W)) && _direction.Y != 1)
            _direction = new Point(0, -1);
        else if ((keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S)) && _direction.Y != -1)
            _direction = new Point(0, 1);
        else if ((keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A)) && _direction.X != 1)
            _direction = new Point(-1, 0);
        else if ((keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D)) && _direction.X != -1)
            _direction = new Point(1, 0);

        _moveTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_moveTimer >= _moveDelay)
        {
            _moveTimer = 0;
            MoveSnake();
        }

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _blinkTimer += elapsed;
        if (_bonusFood == null)
        {
            _bonusSpawnTimer += elapsed;
            if (_bonusSpawnTimer >= 10f)
            {
                SpawnBonusFood();
                _bonusSpawnTimer = 0;
            }
        }
        else
        {
            _bonusTimer += elapsed;
            if (_bonusTimer >= BonusDuration)
            {
                _bonusFood = null;
                _bonusTimer = 0;
            }
        }
    }

    private void UpdateGameOver(KeyboardState keyboard)
    {
        if (IsKeyPressed(keyboard, Keys.Space) || IsKeyPressed(keyboard, Keys.Enter))
            _state = GameState.Menu;
        if (keyboard.IsKeyDown(Keys.Escape))
            _state = GameState.Menu;
    }

    private bool IsKeyPressed(KeyboardState current, Keys key)
    {
        return current.IsKeyDown(key) && !_prevKeyboard.IsKeyDown(key);
    }

    private void MoveSnake()
    {
        var newHead = new Point(_snake[0].X + _direction.X, _snake[0].Y + _direction.Y);

        if (newHead.X < 0 || newHead.X >= GridWidth || newHead.Y < 0 || newHead.Y >= GridHeight)
        {
            SaveHighScore();
            _state = GameState.GameOver;
            return;
        }

        if (_snake.Contains(newHead))
        {
            SaveHighScore();
            _state = GameState.GameOver;
            return;
        }

        _snake.Insert(0, newHead);

        if (newHead == _food)
        {
            _score++;
            float minDelay = 0.03f;
            float speedUp = (_score / 5) * 0.01f;
            _moveDelay = Math.Max(minDelay, SpeedByDifficulty[_difficulty] - speedUp);
            SpawnFood();
        }
        else if (_bonusFood.HasValue && newHead == _bonusFood.Value)
        {
            _score += 5;
            _bonusFood = null;
            _bonusTimer = 0;
            _snake.RemoveAt(_snake.Count - 1);
        }
        else
        {
            _snake.RemoveAt(_snake.Count - 1);
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        _spriteBatch.Begin();

        if (_state == GameState.Menu)
            DrawMenu();
        else if (_state == GameState.Playing)
            DrawGame();
        else if (_state == GameState.GameOver)
            DrawGameOver();

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawMenu()
    {
        int centerX = GridWidth * TileSize / 2;
        int totalHeight = UIHeight + GridHeight * TileSize;

        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, GridWidth * TileSize, totalHeight), new Color(20, 20, 30));

        var title = "SNAKE";
        var titleSize = _font.MeasureString(title);
        _spriteBatch.DrawString(_font, title, new Vector2(centerX - titleSize.X / 2, 100), Color.LimeGreen);

        int boxWidth = 330;
        int boxHeight = 240;
        int boxX = centerX - boxWidth / 2;
        int boxY = 200;
        _spriteBatch.Draw(_pixel, new Rectangle(boxX, boxY, boxWidth, boxHeight), new Color(40, 40, 50));
        DrawBorder(boxX, boxY, boxWidth, boxHeight, new Color(80, 80, 100));

        string[] options = { "Play", $"Difficulty: {DifficultyNames[_difficulty]}", "Exit" };
        int startY = boxY + 35;
        for (int i = 0; i < options.Length; i++)
        {
            var text = options[i];
            var size = _font.MeasureString(text);
            bool selected = i == _menuIndex;
            var color = selected ? Color.Yellow : Color.White;

            if (selected)
            {
                _spriteBatch.Draw(_pixel, new Rectangle(boxX + 15, startY + i * 65, boxWidth - 30, 50), new Color(60, 60, 80));
            }

            _spriteBatch.DrawString(_font, text, new Vector2(centerX - size.X / 2, startY + i * 65 + 10), color);
        }

        if (_highScore > 0)
        {
            var hsText = $"Best: {_highScore} ({_highScoreDate})";
            var hsSize = _font.MeasureString(hsText);
            _spriteBatch.DrawString(_font, hsText, new Vector2(centerX - hsSize.X / 2, boxY + boxHeight + 30), Color.Gold);
        }

        var hint = "Use Arrow Keys / WASD";
        var hintSize = _font.MeasureString(hint);
        _spriteBatch.DrawString(_font, hint, new Vector2(centerX - hintSize.X / 2, totalHeight - 60), Color.Gray);
    }

    private void DrawBorder(int x, int y, int w, int h, Color color)
    {
        int thickness = 3;
        _spriteBatch.Draw(_pixel, new Rectangle(x, y, w, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle(x, y + h - thickness, w, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle(x, y, thickness, h), color);
        _spriteBatch.Draw(_pixel, new Rectangle(x + w - thickness, y, thickness, h), color);
    }

    private void DrawGame()
    {
        int screenWidth = GridWidth * TileSize;

        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, screenWidth, UIHeight), new Color(30, 30, 45));

        var scoreText = $"Score: {_score}";
        _spriteBatch.DrawString(_font, scoreText, new Vector2(30, 18), Color.White);

        var diffText = DifficultyNames[_difficulty];
        var diffSize = _font.MeasureString(diffText);
        var diffColor = _difficulty == 0 ? Color.LimeGreen : (_difficulty == 1 ? Color.Orange : Color.Red);
        _spriteBatch.DrawString(_font, diffText, new Vector2((screenWidth - diffSize.X) / 2, 18), diffColor);

        int barWidth = 120;
        int barHeight = 24;
        int barX = screenWidth - barWidth - 30;
        int barY = 18;
        _spriteBatch.Draw(_pixel, new Rectangle(barX, barY, barWidth, barHeight), new Color(50, 50, 60));
        if (_bonusFood.HasValue)
        {
            float remaining = 1f - (_bonusTimer / BonusDuration);
            _spriteBatch.Draw(_pixel, new Rectangle(barX + 2, barY + 2, (int)((barWidth - 4) * remaining), barHeight - 4), Color.Gold);
        }

        _spriteBatch.Draw(_pixel, new Rectangle(0, UIHeight, screenWidth, GridHeight * TileSize), new Color(20, 30, 20));

        var gridColor = new Color(35, 50, 35);
        for (int gx = 0; gx <= GridWidth; gx++)
            _spriteBatch.Draw(_pixel, new Rectangle(gx * TileSize, UIHeight, 1, GridHeight * TileSize), gridColor);
        for (int gy = 0; gy <= GridHeight; gy++)
            _spriteBatch.Draw(_pixel, new Rectangle(0, UIHeight + gy * TileSize, screenWidth, 1), gridColor);

        for (int i = 0; i < _snake.Count; i++)
        {
            var segment = _snake[i];
            var segmentColor = i == 0 ? new Color(100, 255, 100) : new Color(50, 200, 50);
            _spriteBatch.Draw(_pixel,
                new Rectangle(segment.X * TileSize + 1, UIHeight + segment.Y * TileSize + 1, TileSize - 2, TileSize - 2),
                segmentColor);
        }

        _spriteBatch.Draw(_pixel,
            new Rectangle(_food.X * TileSize + 2, UIHeight + _food.Y * TileSize + 2, TileSize - 4, TileSize - 4),
            Color.Crimson);

        if (_bonusFood.HasValue)
        {
            bool isVisible = ((int)(_blinkTimer * 3)) % 2 == 0;
            var bonusColor = isVisible ? Color.Gold : new Color(80, 60, 0);
            _spriteBatch.Draw(_pixel,
                new Rectangle(_bonusFood.Value.X * TileSize + 1, UIHeight + _bonusFood.Value.Y * TileSize + 1, TileSize - 2, TileSize - 2),
                bonusColor);
        }
    }

    private void DrawGameOver()
    {
        DrawGame();
        int centerX = GridWidth * TileSize / 2;
        int centerY = UIHeight + GridHeight * TileSize / 2;

        _spriteBatch.Draw(_pixel, new Rectangle(0, UIHeight, GridWidth * TileSize, GridHeight * TileSize), new Color(0, 0, 0, 150));

        int boxWidth = 360;
        int boxHeight = 180;
        int boxX = centerX - boxWidth / 2;
        int boxY = centerY - boxHeight / 2;
        _spriteBatch.Draw(_pixel, new Rectangle(boxX, boxY, boxWidth, boxHeight), new Color(40, 20, 20));
        DrawBorder(boxX, boxY, boxWidth, boxHeight, Color.DarkRed);

        var gameOverText = "GAME OVER";
        var gameOverSize = _font.MeasureString(gameOverText);
        _spriteBatch.DrawString(_font, gameOverText, new Vector2(centerX - gameOverSize.X / 2, boxY + 25), Color.Red);

        var scoreText = $"Score: {_score}";
        var scoreSize = _font.MeasureString(scoreText);
        _spriteBatch.DrawString(_font, scoreText, new Vector2(centerX - scoreSize.X / 2, boxY + 60), Color.White);

        if (_score >= _highScore && _score > 0)
        {
            var recordText = "NEW RECORD!";
            var recordSize = _font.MeasureString(recordText);
            _spriteBatch.DrawString(_font, recordText, new Vector2(centerX - recordSize.X / 2, boxY + 100), Color.Gold);
        }

        var hintText = "Press Space";
        var hintSize = _font.MeasureString(hintText);
        _spriteBatch.DrawString(_font, hintText, new Vector2(centerX - hintSize.X / 2, boxY + 140), Color.Gray);
    }
}
