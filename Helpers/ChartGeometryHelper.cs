using System;
using System.Windows;
using System.Windows.Media;

namespace Nastiks.Helpers
{
    public static class ChartGeometryHelper
    {
        public static Geometry CreateDonutSliceGeometry(Point center, double outerRadius, double innerRadius, double startAngle, double sweepAngle)
        {
            if (sweepAngle <= 0.01)
            {
                return Geometry.Empty;
            }

            if (sweepAngle >= 360)
            {
                sweepAngle = 359.99;
            }

            var startRadians = DegreesToRadians(startAngle);
            var endRadians = DegreesToRadians(startAngle + sweepAngle);

            var outerStart = PointOnCircle(center, outerRadius, startRadians);
            var outerEnd = PointOnCircle(center, outerRadius, endRadians);
            var innerEnd = PointOnCircle(center, innerRadius, endRadians);
            var innerStart = PointOnCircle(center, innerRadius, startRadians);
            var isLargeArc = sweepAngle > 180;

            var figure = new PathFigure
            {
                StartPoint = outerStart,
                IsClosed = true,
                IsFilled = true
            };

            figure.Segments.Add(new ArcSegment
            {
                Point = outerEnd,
                Size = new Size(outerRadius, outerRadius),
                IsLargeArc = isLargeArc,
                SweepDirection = SweepDirection.Clockwise
            });

            figure.Segments.Add(new LineSegment(innerEnd, true));

            figure.Segments.Add(new ArcSegment
            {
                Point = innerStart,
                Size = new Size(innerRadius, innerRadius),
                IsLargeArc = isLargeArc,
                SweepDirection = SweepDirection.Counterclockwise
            });

            return new PathGeometry(new[] { figure });
        }

        private static Point PointOnCircle(Point center, double radius, double angleInRadians)
        {
            return new Point(
                center.X + radius * Math.Cos(angleInRadians),
                center.Y + radius * Math.Sin(angleInRadians));
        }

        private static double DegreesToRadians(double angleInDegrees)
        {
            return Math.PI * angleInDegrees / 180.0;
        }
    }
}
