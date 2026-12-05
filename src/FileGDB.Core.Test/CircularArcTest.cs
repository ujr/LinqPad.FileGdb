using System;
using FileGDB.Core.Geometry;
using Xunit;

namespace FileGDB.Core.Test;

public class CircularArcTest
{
	[Fact]
	public void CanArcLength()
	{
		var l0 = CircularArc.ArcLength(1.0, 0.0);
		Assert.Equal(0.0, l0);
		var l1 = CircularArc.ArcLength(1.0, Math.PI);
		Assert.Equal(Math.PI, l1);
		var l2 = CircularArc.ArcLength(1.0, -Math.PI);
		Assert.Equal(Math.PI, l2);
		var l3 = CircularArc.ArcLength(1.0, 3 * Math.PI);
		Assert.Equal(3 * Math.PI, l3);
		var l4 = CircularArc.ArcLength(2.0, -4 * Math.PI);
		Assert.Equal(8 * Math.PI, l4);
		var l5 = CircularArc.ArcLength(0.0, Math.PI);
		Assert.Equal(0.0, l5);
		var l6 = CircularArc.ArcLength(-1.0, Math.PI);
		Assert.Equal(0.0, l6);
	}

	[Fact]
	public void CanCentroid()
	{
		const int precision = 9;

		var center = new XY(2, 3);
		const double radius = 5.0;

		// full circle (centroid is the center):
		var c1 = CircularArc.Centroid(center, radius, 0.0, 2 * Math.PI);
		Assert.Equal(center.X, c1.X, precision);
		Assert.Equal(center.Y, c1.Y, precision);

		// half circle (centroid is 0.6366 from center to midpoint or arc):
		const double twoOverPi = 2.0 / Math.PI; // 0.6366...
		var c2 = CircularArc.Centroid(center, radius, 0.0, Math.PI);
		Assert.Equal(center.X, c2.X, precision);
		Assert.Equal(center.Y + radius * twoOverPi, c2.Y, precision);
		var c3 = CircularArc.Centroid(center, radius, 0.5 * Math.PI, Math.PI);
		Assert.Equal(center.X - radius * twoOverPi, c3.X, precision);
		Assert.Equal(center.Y, c3.Y, precision);
		var c4 = CircularArc.Centroid(center, radius, 0.5 * Math.PI, -Math.PI);
		Assert.Equal(center.X + radius * twoOverPi, c4.X, precision);
		Assert.Equal(center.Y, c4.Y, precision);

		// extremely short arc (almost a point)
		var c5 = CircularArc.Centroid(center, radius, 0.0, 0.00001);
		Assert.Equal(center.X + radius, c5.X, precision / 2);
		Assert.Equal(center.Y, c5.Y, precision / 2);
		var c6 = CircularArc.Centroid(center, radius, -0.5 * Math.PI, 0.00001);
		Assert.Equal(center.X, c6.X, precision / 2);
		Assert.Equal(center.Y - radius, c6.Y, precision / 2);

		// start=end angle (point on circle, must avoid division by zero):
		var c7 = CircularArc.Centroid(new XY(0,0), 1.0, 0.5, 0.0);
		Assert.Equal(Math.Cos(0.5), c7.X, precision);
		Assert.Equal(Math.Sin(0.5), c7.Y, precision);
	}

	[Fact]
	public void CanBoundingBox()
	{
		const int precision = 8;

		var a = new XY(1, 1);
		var b = new XY(2, 4);
		var c = new XY(5, 3);

		var b1 = CircularArc.BoundingBox(a, b, c);
		Assert.NotNull(b1);
		Assert.Equal(0.7639320225, b1.XMin, precision);
		Assert.Equal(1.0, b1.YMin);
		Assert.Equal(5.0, b1.XMax);
		Assert.Equal(4.2360679775, b1.YMax, precision);

		var b2 = CircularArc.BoundingBox(b, c, a);
		Assert.NotNull(b2);
		Assert.Equal(1.0, b2.XMin);
		Assert.Equal(-0.2360679775, b2.YMin, precision);
		Assert.Equal(5.2360679775, b2.XMax, precision);
		Assert.Equal(4.2360679775, b2.YMax, precision);

		var b3 = CircularArc.BoundingBox(c, a, b);
		Assert.NotNull(b3);
		Assert.Equal(0.7639320225, b3.XMin, precision);
		Assert.Equal(-0.2360679775, b3.YMin, precision);
		Assert.Equal(5.2360679775, b3.XMax, precision);
		Assert.Equal(4.0, b3.YMax);

		// degenerate case: collinear points (assume straight line)
		var b11 = CircularArc.BoundingBox(a, b, b);
		Assert.Equal(Math.Min(a.X, b.X), b11.XMin);
		Assert.Equal(Math.Min(a.Y, b.Y), b11.YMin);
		Assert.Equal(Math.Max(a.X, b.X), b11.XMax);
		Assert.Equal(Math.Max(a.Y, b.Y), b11.YMax);

		// degenerate case: collinear points (assume straight line)
		var b12 = CircularArc.BoundingBox(c, a, c);
		Assert.Equal(Math.Min(a.X, c.X), b12.XMin);
		Assert.Equal(Math.Min(a.Y, c.Y), b12.YMin);
		Assert.Equal(Math.Max(a.X, c.X), b12.XMax);
		Assert.Equal(Math.Max(a.Y, c.Y), b12.YMax);

		// degenerate case: all three points the same (bbox is this point)
		var b13 = CircularArc.BoundingBox(a, a, a);
		Assert.Equal(a.X, b13.XMin);
		Assert.Equal(a.Y, b13.YMin);
		Assert.Equal(a.X, b13.XMax);
		Assert.Equal(a.Y, b13.YMax);

		// empty points (NaN coordinates) are excluded from bbox computation
		var b14 = CircularArc.BoundingBox(a, b, XY.Empty);
		Assert.Equal(Math.Min(a.X, b.X), b14.XMin);
		Assert.Equal(Math.Min(a.Y, b.Y), b14.YMin);
		Assert.Equal(Math.Max(a.X, b.X), b14.XMax);
		Assert.Equal(Math.Max(a.Y, b.Y), b14.YMax);
		var b15 = CircularArc.BoundingBox(XY.Empty, b, XY.Empty);
		Assert.Equal(b.X, b15.XMin);
		Assert.Equal(b.Y, b15.YMin);
		Assert.Equal(b.X, b15.XMax);
		Assert.Equal(b.Y, b15.YMax);

		// all three points empty gives empty bounding box
		var b16 = CircularArc.BoundingBox(XY.Empty, XY.Empty, XY.Empty);
		Assert.NotNull(b16);
		Assert.True(b16.IsEmpty);
	}

	[Fact]
	public void CanCentralAngle()
	{
		var a = new XY(2, 1);
		var b = new XY(1, 2);
		var o = new XY(0, 0);

		const int precision = 9; // decimal places
		const double twoPi = 2.0 * Math.PI;

		Assert.Equal(0.6435011088, CircularArc.CentralAngle(a, o, b), precision);
		Assert.Equal(5.6396841984, CircularArc.CentralAngle(a, o, b, true), precision);
		Assert.Equal(5.6396841984, CircularArc.CentralAngle(b, o, a), precision);
		Assert.Equal(0.6435011088, CircularArc.CentralAngle(b, o, a, true), precision);

		Assert.Equal(0.6435011088, CircularArc.CentralAngle(-a, o, -b), precision);
		Assert.Equal(5.6396841984, CircularArc.CentralAngle(-a, o, -b, true), precision);
		Assert.Equal(5.6396841984, CircularArc.CentralAngle(-b, o, -a), precision);
		Assert.Equal(0.6435011088, CircularArc.CentralAngle(-b, o, -a, true), precision);

		Assert.Equal(0.0, CircularArc.CentralAngle(a, o, a), precision);
		// TODO is this really correct/desired?
		Assert.Equal(twoPi, CircularArc.CentralAngle(a, o, a, true), precision);

		// All three points the same gives NaN:
		Assert.True(double.IsNaN(CircularArc.CentralAngle(a, a, a)));
		Assert.True(double.IsNaN(CircularArc.CentralAngle(o, o, o)));

		// Empty input point (NaN) gives NaN:
		Assert.True(double.IsNaN(CircularArc.CentralAngle(XY.Empty, o, b)));
		Assert.True(double.IsNaN(CircularArc.CentralAngle(a, XY.Empty, b)));
		Assert.True(double.IsNaN(CircularArc.CentralAngle(a, o, XY.Empty)));
	}

	[Fact]
	public void CanCircumcircle()
	{
		// Data and expected results from
		// https://math.stackexchange.com/questions/213658/get-the-equation-of-a-circle-when-given-3-points

		var a = new XY(1, 1);
		var b = new XY(2, 4);
		var c = new XY(5, 3);
		// Circumference: radius=sqrt(5), center=(3,2)

		const int precision = 9; // decimal places

		Assert.Equal(Math.Sqrt(5), CircularArc.CircumcircleRadius(a, b, c), precision);

		var r = CircularArc.Circumcircle(a, b, c, out var center);
		Assert.Equal(Math.Sqrt(5), r, precision);
		Assert.Equal(3.0, center.X, precision);
		Assert.Equal(2.0, center.Y, precision);

#pragma warning disable CS0618 // Type or member is obsolete
		r = CircularArc.CircumcircleOld(a, b, c, out center);
#pragma warning restore CS0618 // Type or member is obsolete
		Assert.Equal(Math.Sqrt(5), r, precision);
		Assert.Equal(3.0, center.X, precision);
		Assert.Equal(2.0, center.Y, precision);

		// Collinear points (circumcircle does not exist):
		r = CircularArc.Circumcircle(new XY(1, 1), new XY(2, 2), new XY(4, 4), out center);
		Assert.True(double.IsInfinity(r) && center.IsEmpty);

		// All three points the same (circumcircle does not exist):
		r = CircularArc.Circumcircle(a, a, a, out center);
		Assert.True(double.IsInfinity(r) && center.IsEmpty);

		// TODO different quadrants
	}
}
