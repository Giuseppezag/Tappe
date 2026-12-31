using System;
using Windows.Foundation;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VideoCreatorStudio.Controls
{
    /// <summary>Dispone i figli in riga e va a capo quando non c'è più spazio.</summary>
    public sealed class WrapPanel : Panel
    {
        public double Spacing { get; set; } = 6;
        public double RunSpacing { get; set; } = 6;

        protected override Size MeasureOverride(Size available)
        {
            double max = double.IsInfinity(available.Width) ? double.MaxValue : available.Width;
            double x = 0, y = 0, row = 0, width = 0;
            foreach (var c in Children)
            {
                c.Measure(new Size(max, double.PositiveInfinity));
                var d = c.DesiredSize;
                if (d.Width == 0 && d.Height == 0) continue;
                if (x > 0 && x + d.Width > max) { y += row + RunSpacing; x = 0; row = 0; }
                x += d.Width + Spacing;
                row = Math.Max(row, d.Height);
                width = Math.Max(width, x - Spacing);
            }
            return new Size(Math.Min(width, max), y + row);
        }

        protected override Size ArrangeOverride(Size final)
        {
            double x = 0, y = 0, row = 0;
            foreach (var c in Children)
            {
                var d = c.DesiredSize;
                if (d.Width == 0 && d.Height == 0) { c.Arrange(new Rect(0, 0, 0, 0)); continue; }
                if (x > 0 && x + d.Width > final.Width) { y += row + RunSpacing; x = 0; row = 0; }
                c.Arrange(new Rect(x, y, Math.Min(d.Width, final.Width), d.Height));
                x += d.Width + Spacing;
                row = Math.Max(row, d.Height);
            }
            return final;
        }
    }
}
