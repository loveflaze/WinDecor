using System;
using System.Windows;
using System.Windows.Media;

namespace WinDecor.Effects
{
    /// <summary>Рисует и двигает снежинки.</summary>
    internal sealed class SnowCanvas : FrameworkElement
    {
        private struct Flake
        {
            public double X, Y, R, Fall, Phase, Freq, Amp;
            public int Brush;
        }

        private static readonly Brush[] FlakeBrushes = CreateBrushes();

        private readonly Random _rnd = new();
        private Flake[] _flakes = Array.Empty<Flake>();
        private int _wantedCount;
        private bool _needsLayout = true;
        private double _time;

        public SnowCanvas()
        {
            IsHitTestVisible = false;
            SizeChanged += (_, _) => _needsLayout = true;
        }

        private static Brush[] CreateBrushes()
        {
            // Мягкие «пушистые» снежинки: белый центр, прозрачный край
            var result = new Brush[6];
            for (int i = 0; i < result.Length; i++)
            {
                double a = 0.45 + i * 0.1; // дальние — прозрачнее, ближние — ярче
                var b = new RadialGradientBrush();
                b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * a), 255, 255, 255), 0.0));
                b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * a * 0.7), 245, 250, 255), 0.55));
                b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));
                b.Freeze();
                result[i] = b;
            }
            return result;
        }

        public void SetCount(int count)
        {
            _wantedCount = Math.Max(0, count);
            if (ActualWidth > 0 && _flakes.Length != _wantedCount)
                Resize(spreadVertically: _flakes.Length == 0);
        }

        private void Resize(bool spreadVertically)
        {
            var old = _flakes;
            var arr = new Flake[_wantedCount];
            for (int i = 0; i < arr.Length; i++)
            {
                if (i < old.Length && !spreadVertically) arr[i] = old[i];
                else arr[i] = NewFlake(randomY: true);
            }
            _flakes = arr;
        }

        private Flake NewFlake(bool randomY)
        {
            double w = Math.Max(1, ActualWidth), h = Math.Max(1, ActualHeight);
            double depth = Math.Pow(_rnd.NextDouble(), 1.8); // мелких больше, чем крупных
            double r = 1.4 + depth * 4.2;
            return new Flake
            {
                R = r,
                X = _rnd.NextDouble() * w,
                Y = randomY ? _rnd.NextDouble() * h : -r - _rnd.NextDouble() * 40,
                Fall = 28 + r * 16 + _rnd.NextDouble() * 15,       // пикс./сек
                Phase = _rnd.NextDouble() * Math.PI * 2,
                Freq = 0.4 + _rnd.NextDouble() * 1.1,
                Amp = 8 + _rnd.NextDouble() * 30,
                Brush = Math.Min(FlakeBrushes.Length - 1, (int)(depth * FlakeBrushes.Length))
            };
        }

        /// <summary>Шаг анимации. dt — секунды с прошлого кадра.</summary>
        public void Step(double dt, double speed, double wind)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 1 || h < 1) return;

            if (_needsLayout || _flakes.Length != _wantedCount)
            {
                Resize(spreadVertically: _flakes.Length == 0);
                _needsLayout = false;
            }

            _time += dt;
            for (int i = 0; i < _flakes.Length; i++)
            {
                ref Flake f = ref _flakes[i];
                f.Y += f.Fall * speed * dt;
                f.X += (Math.Sin(_time * f.Freq + f.Phase) * f.Amp + wind * (f.R / 3.0)) * dt;

                if (f.Y - f.R > h)
                    f = NewFlake(randomY: false);

                if (f.X < -20) f.X += w + 40;
                else if (f.X > w + 20) f.X -= w + 40;
            }
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            var flakes = _flakes;
            for (int i = 0; i < flakes.Length; i++)
            {
                var f = flakes[i];
                dc.DrawEllipse(FlakeBrushes[f.Brush], null, new Point(f.X, f.Y), f.R, f.R);
            }
        }
    }
}
