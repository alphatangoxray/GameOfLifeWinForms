namespace GameOfLifeWinForms;

using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using GameOfLife;

public partial class GameOfLifeUI : Form {
    private readonly SKControl _skControl;
    private SKBitmap? _skBitmap;

    private bool isFullScreen = false;
    private FormBorderStyle prevBorderStyle;
    private FormWindowState prevWindowState;
    private Rectangle prevBounds;

    private readonly GameOfLife _GOL;
    private int _resolutionFactor = 4;
    private bool _showStats = true;

    private readonly SKFont _stats_font = new()  { Size = 14.0f };
    private readonly SKPaint _stats_paint = new () {
        Color = SKColors.Yellow,
        IsAntialias = true,
        IsStroke = false
    };

    private SKPaint _cell_paint = new () {
        Color = SKColors.Blue,
        IsAntialias = true,
        StrokeWidth = 1,
        Style = SKPaintStyle.StrokeAndFill
    };

    private bool _showSeedPicker = false;
    private Picker? _seedPicker;
    private bool _showColorPicker = false;
    private Picker? _colorPicker;
    
    private double _tfps = 20;  //target FPS
    private double _afps = 0; //actual FPS

    private readonly Stopwatch _stopwatch = new ();

    private double _lastRenderTime = 0;

    private readonly Dictionary<string, SKColor> _allColors;

    private int _x = 0;
    private int _y = 0;
    private bool _lmd = false; //left mouse down
    private bool _rmd = false; //right mouse down
    private int _mouse_selection_radius = 10;

    private bool _pause = false;

    public GameOfLifeUI() {
        _GOL = new GameOfLife();
        _allColors = (new SKColors()).ToColorDictionary();

        this.KeyPreview = true;
        this.Text = "Game Of Life - Winforms Example";
        this.Size = new Size(800, 600);

        // Initialize the Skia OpenGL Control
        _skControl = new SKControl();
        _skControl.Dock = DockStyle.Fill;
        _skControl.PaintSurface += OnPaintSurface;
        _skControl.MouseMove += OnMouseMove;
        _skControl.MouseDown += OnMouseDown;
        _skControl.MouseUp += OnMouseUp; 
        _skControl.MouseWheel += OnMouseWheel;
        _skControl.Focus();

        this.Controls.Add(_skControl);
        this.Resize += OnResize;

        _GOL.SetResolution(_skControl.Height / _resolutionFactor, _skControl.Width / _resolutionFactor);
        _GOL.Randomize();

        _stopwatch.Start();
        Application.Idle += OnApplicationIdle;
    }

    private void OnMouseMove(object? sender, MouseEventArgs e) {
        _x = e.X;
        _y = e.Y;
    }

    private void OnMouseDown(object? sender, MouseEventArgs e) {
        if (e.Button == MouseButtons.Left) {
            _lmd = true;
        }
        if (e.Button == MouseButtons.Right) {
            _rmd = true;
        }
    }

    private void OnMouseUp(object? sender, MouseEventArgs e) {
        if (e.Button == MouseButtons.Left) {
            _lmd = false;
        }
        if (e.Button == MouseButtons.Right) {
            _rmd = false;
        }
    }

    private void OnMouseWheel(object? sender, MouseEventArgs e) {
        if (e.Delta > 0) {
            _mouse_selection_radius = Math.Min(100, _mouse_selection_radius + 2);
        }
        else if (e.Delta < 0) {
            _mouse_selection_radius = Math.Max(1, _mouse_selection_radius - 2);
        }
    }

    private void OnResize(object? sender, EventArgs e) {
        _skControl.Width = this.ClientSize.Width;
        _skControl.Height = this.ClientSize.Height;
        ReInitializeGame();
        _skControl.Invalidate();
    }

    private void OnApplicationIdle(object? sender, EventArgs e) {
        // While the application has no other messages to process, keep rendering
        while (!NativeMethods.IsMessageAvailable())  {
            UpdateAndRedraw();
            _skControl.Invalidate();
        }
    }


    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
        switch (keyData) {
            case Keys.Escape: Application.Exit(); break;
            case Keys.F11:  ToggleFullScreen(); break;
            case Keys.Oemplus:
            case Keys.Add:
                _tfps +=1;
                break;
            case Keys.OemMinus:
            case Keys.Subtract:
                _tfps = Math.Max(1, _tfps - 1);
                break;
            case Keys.H:
                _GOL.Initialize("Herschel Climber");
                break;
            case Keys.R:
                _cell_paint.Color = SKColors.Red;
                break;
            case Keys.Tab:
                _showStats = !_showStats;
                break;
            case Keys.Space:
            case Keys.S:
                if (_showColorPicker) break;
                _showSeedPicker = !_showSeedPicker;
                break;
            case Keys.C:
                if (_showSeedPicker) break;
                _showColorPicker = !_showColorPicker;
                break;
            case Keys.P:
                _pause = !_pause;
                break;
            case Keys.Up:
                _seedPicker?.Previous();
                _colorPicker?.Previous();
                break;
            case Keys.Down:
                _seedPicker?.Next();
                _colorPicker?.Next();
                break;
            case Keys.PageUp:
                _seedPicker?.PageUp();
                _colorPicker?.PageUp();
                break;
            case Keys.PageDown:
                _seedPicker?.PageDown();
                _colorPicker?.PageDown();
                break;  
            case Keys.Enter:
                if (_seedPicker != null) {
                    var seed_name = _seedPicker.Selected();
                    InitializeGame(seed_name);
                    _showSeedPicker = false;
                }
                if (_colorPicker != null) {
                    var color_name = _colorPicker.Selected();
                    if (_allColors.ContainsKey(color_name)) {
                        _cell_paint.Color = _allColors[color_name];
                    }
                    _showColorPicker = false;
                }
                break;
        }

        //Use digit keys to control resolution:
        if (keyData >= Keys.D1 && keyData <= Keys.D9) {
            _resolutionFactor = (keyData - Keys.D0) * 2; //factor will be 2 to 18
            ReInitializeGame();
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ReInitializeGame() {
        InitializeGame(_GOL.CurrentSeedName);
    }

    private void InitializeGame(string new_seed) {
        _GOL.SetResolution(_skControl.Height / _resolutionFactor, _skControl.Width / _resolutionFactor);
        _GOL.Initialize(new_seed);

        var rect = CalculatePickerRect();
        _seedPicker?.Initialize(rect);
        _colorPicker?.Initialize(rect);
    }

    private void UpdateAndRedraw() {
        // 1. Calculate current time and throttle to target FPS
        double currentTime = _stopwatch.Elapsed.TotalSeconds;
        double deltaTime = (double)(currentTime - _lastRenderTime);
        if (_tfps > 0) {
            var interval = 1.0 / _tfps;
            if (deltaTime < interval) return;
            _afps = deltaTime > 0 ? 1.0 / deltaTime : _afps;
        }
        _lastRenderTime = currentTime;

        if (_skControl.Width <= 0 || _skControl.Height <= 0) return;

        // Ensure bitmap exists and matches window size
        if (_skBitmap == null || _skBitmap.Width != _skControl.Width || _skBitmap.Height != _skControl.Height) {
            var oldBitmap = _skBitmap;
            _skBitmap = new SKBitmap(_skControl.Width, _skControl.Height);
            oldBitmap?.Dispose();
        }

        using var canvas = new SKCanvas(_skBitmap);
        canvas.Clear(SKColors.Black);

        //Handle mouse down.  Left mouse = set cells alive, right mouse = set cells dead
        if (_lmd || _rmd) {
            var points = GeometryHelper.GetPointsInCircle(_x, _y, _mouse_selection_radius);

            foreach (var p in points) {
                //Calculate cell coordinates:
                int cell_x = p.X / _resolutionFactor;
                int cell_y = p.Y / _resolutionFactor;
                if (cell_x >= 0 && cell_x < _GOL.Cols && cell_y >= 0 && cell_y < _GOL.Rows) {
                    _GOL.CurrentGeneration[cell_y, cell_x] = _rmd ? false : true;
                }
            }
        }

        int alive_count = 0;
        SKCell _cell = new(5f);

        //Draw current generation:
        for (int i = 0; i < _GOL.Rows; i++) {
            for (int j = 0; j < _GOL.Cols; j++) {
                if (_GOL.CurrentGeneration[i, j]) {
                    //Calculate cell rectangle:
                    float left = (float)j * _resolutionFactor;
                    float top = (float)i * _resolutionFactor;
                    float right = left + _resolutionFactor;
                    float bottom = top + _resolutionFactor;
                    var r = new SKRect(left, top, right, bottom);
                    //canvas.DrawRect(r,_cell_paint);  //old way

                    _cell.SetRect(r);
                    _cell.SetNeighbors(_GOL.GetNeighbors(i, j));
                    canvas.DrawCell(_cell, _cell_paint);

                    alive_count++;
                }
            }
        }

        if (_showStats) {
            var xpos = 10;
            var ypos = 20;
            var vspace = 20;
            canvas.DrawText("WINDOW SIZE: " + _skControl.Width + "x" + _skControl.Height, xpos, ypos, _stats_font, _stats_paint);
            canvas.DrawText("RESOLUTION: " + _GOL.Cols + "x" + _GOL.Rows, xpos, ypos+=vspace, _stats_font, _stats_paint);
            canvas.DrawText("TARGET FPS: " + _tfps, xpos, ypos+=vspace, _stats_font, _stats_paint);
            canvas.DrawText("ACTUAL FPS: " + _afps, xpos, ypos+=vspace, _stats_font, _stats_paint);
            canvas.DrawText("LIVE CELLS: " + alive_count, xpos, ypos+=vspace, _stats_font, _stats_paint);
            canvas.DrawText("GENERATION: " + _GOL.Generation, xpos, ypos+=vspace, _stats_font, _stats_paint);
            canvas.DrawText("CURRENT SEED: " + _GOL.CurrentSeedName, xpos, ypos+=vspace, _stats_font, _stats_paint);
            if (_seedPicker != null) {
                canvas.DrawText("FONT SIZE: " + _seedPicker.GetMenuTextSize(), xpos, ypos+=vspace, _stats_font, _stats_paint);
            }
            canvas.DrawText("MOUSE POS: " + _x + "," + _y, xpos, ypos+=vspace, _stats_font, _stats_paint);
        }

        if (_showSeedPicker) {
            if (_seedPicker == null) {
                var rect = CalculatePickerRect();
                var names = _GOL.GetSeedNames();
                _seedPicker = new Picker(rect, "Please Pick a Seed", names);
            }
            _seedPicker.Draw(canvas);
        }
        else {
            _seedPicker = null;
        }

        if (_showColorPicker) {
            if (_colorPicker == null) {
                var rect = CalculatePickerRect();
                _colorPicker = new Picker(rect, "Please Pick a Color", _allColors.Keys.ToArray());
            }
            _colorPicker.Draw(canvas);
        }
        else {
            _colorPicker = null;
        }

        canvas.DrawCircle(_x, _y, _mouse_selection_radius, new SKPaint() {
            Color = SKColors.White,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 2
        });

        //Increment to next generation if not paused
        if (!_pause) _GOL.NextGeneration();

    }

    private SKRect CalculatePickerRect() {
        //Initialize Picker window to Center:
        float x_pct = .4f;
        float y_pct = .8f;
        
        float wLeft = _skControl.Width * (1-x_pct) / 2;
        float wRight = wLeft + _skControl.Width * x_pct;
        float wTop = _skControl.Height * (1-y_pct) / 2;
        float wBottom = wTop + _skControl.Height * y_pct;

        return new SKRect(wLeft, wTop, wRight, wBottom);
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e) {
        if (_skBitmap != null) {
            e.Surface.Canvas.DrawBitmap(_skBitmap, 0, 0);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        _skBitmap?.Dispose();
        base.OnFormClosing(e);
    }

    private void ToggleFullScreen() {
        if (!isFullScreen) {
            // Save current state
            prevBorderStyle = this.FormBorderStyle;
            prevWindowState = this.WindowState;
            prevBounds = this.Bounds;

            // Go Fullscreen
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            isFullScreen = true;
        }
        else {
            // Restore state
            this.FormBorderStyle = prevBorderStyle;
            this.WindowState = prevWindowState;
            this.Bounds = prevBounds;
            isFullScreen = false;
        }
    }


}


