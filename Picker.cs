namespace GameOfLifeWinForms;

using SkiaSharp;
public class Picker {
    private readonly string _title;
    private readonly string[] _items;
    private readonly int _maxEntriesVisible;
    private SKRect _windowPosition;
    private SKRect _windowInner;
    private SKPaint _windowPaint = new () {
        Color = SKColors.White,
        IsAntialias = true,
        StrokeWidth = 1,
        Style = SKPaintStyle.StrokeAndFill
    };
    private SKPaint _menuPaint = new () {
        Color = SKColors.LightSteelBlue,
        IsAntialias = true,
        IsStroke = false
    };
    private SKFont _menuFont = new () { Size = 40.0f };

    private float _rowHeight;
    private float _borderWidth = 5;

    private int _selected = 0;
    private int _offset = 0;
    
    public Picker(SKRect Position, string Title, string[] Items, int MaxEntriesVisible = 14) {
        _title = Title;
        _items = Items;
        _maxEntriesVisible = MaxEntriesVisible;
        this.Initialize(Position);
    }

    public void Initialize(SKRect Position) {
        _windowPosition = Position;

        _windowInner = new SKRect(
            Position.Left   + _borderWidth, 
            Position.Top    + _borderWidth, 
            Position.Right  - _borderWidth, 
            Position.Bottom - _borderWidth
        );

        _rowHeight = _windowInner.Height / (_maxEntriesVisible+1);

        //Adjust text size based on our list of items:
        _menuFont.Size = 40f;
        foreach (var item in _items) {
            _menuFont.MeasureText(item, out SKRect bounds);
            while (bounds.Height > .6f * _rowHeight) {
                _menuFont.Size -= 1f;
                _menuFont.MeasureText(item, out bounds);
            }
            while (bounds.Width > 0.9f * _windowInner.Width) {
                _menuFont.Size -= 1f;
                _menuFont.MeasureText(item, out bounds);
            }
        }
    }

    public string GetMenuTextSize() {
        return "" + _menuFont.Size;
    }

    public void Draw(SKCanvas canvas) {
        //Draw the window:
        _windowPaint.Color = SKColors.White;
        canvas.DrawRect(_windowPosition, _windowPaint);
        _windowPaint.Color = SKColors.Black;
        canvas.DrawRect(_windowInner, _windowPaint);

        //Center the title:
        var bounds = new SKRect();
        var title_width = _menuFont.MeasureText(_title, out bounds);
        var xTitle = _windowInner.Left + (_windowInner.Width - title_width) / 2;
        var yTitle = _windowInner.Top + _rowHeight - (_rowHeight + bounds.Top)/2;
        canvas.DrawText(_title, xTitle, yTitle, _menuFont, _menuPaint);
        
        //Draw the title separator line:
        _windowPaint.Color = SKColors.White;
        canvas.DrawRect(_windowInner.Left, _windowInner.Top + _rowHeight-2, _windowInner.Width, 2, _windowPaint);        
        
        //Calc x position and width for all items:
        var x = _windowInner.Left+_borderWidth;
        var w = _windowInner.Width - _borderWidth*2;

        //Draw the items:
        for (int i=0; i<_maxEntriesVisible; i++) {
            int idx = i+_offset;
            if (idx >= _items.Length) break;
            
            var y = _windowInner.Top+_rowHeight*(i+1);

            //Highlight selected:
            if (idx == _selected) {
                _windowPaint.Color = SKColors.Blue;
                canvas.DrawRect(x, y+_borderWidth, w, _rowHeight-2*_borderWidth, _windowPaint);
            }
            
            //try to center text in row.  
            //(bounds.Top is negative here becuase it's measured from baseline at 0)
            _menuFont.MeasureText(_items[idx], out bounds);
            var text_y = y + _rowHeight - (_rowHeight + bounds.Top)/2;

            canvas.DrawText(_items[idx], x+_borderWidth, text_y, _menuFont, _menuPaint);
        }
    }

    public void Next(bool bWrap = true) {
        _selected++;

        //Did we reach the end?
        if (_selected >= _items.Length) {
            if (bWrap) {
                _selected = 0;
                _offset = 0;
            }
            else {
                _selected = _items.Length-1;
            }
        }

        //need to offset list 
        if (_selected - _offset >= _maxEntriesVisible) {
            _offset++;
        }
    }

    public void Previous(bool bWrap = true) {
        _selected--;

        //Did we reach the beginning?
        if (_selected < 0) {
            if (bWrap) {
                _selected = _items.Length-1;
                if (_items.Length > _maxEntriesVisible) {
                    _offset = _items.Length - _maxEntriesVisible;
                }
            }
            else {
                _selected = 0;
            }
        }

        //decrement offset if needed
        if (_selected - _offset < 0) {
            _offset = _selected;
        }
        
    }

    public void PageUp() {
        for (int i=0; i<_maxEntriesVisible; i++) {
            this.Previous(false);
        }
    }

    public void PageDown() {
        for (int i=0; i<_maxEntriesVisible; i++) {
            this.Next(false);
        }
    }

    public string Selected() {
        return _items[_selected];
    }

}