using System;
using System.Collections.Generic;
using System.Linq;
using FileGDB.Core.Geometry;
using FileGDB.Core.Shapes;
using Xunit;

namespace FileGDB.Core.Test;

/// <summary>
/// Unit tests for the default <see cref="IShapeEngine"/> implementation
/// (with OGC conventions for ring orientation / area computation).
/// </summary>
public class ShapeEngineTest
{
	private IShapeEngine Engine => ShapeEngine.Default;

	[Fact]
	public void CanGetLength()
	{
		const int precision = 9;

		Assert.Equal(0.0, Engine.GetLength(Shape.Null));
		Assert.Equal(0.0, Engine.GetLength(Box()));
		Assert.Equal(4.0, Engine.GetLength(Box(0, 0, 1, 1)));
		Assert.Equal(0.0, Engine.GetLength(Point()));
		Assert.Equal(0.0, Engine.GetLength(Point(1.2, 3.4)));
		Assert.Equal(0.0, Engine.GetLength(Multipoint()));
		Assert.Equal(0.0, Engine.GetLength(Multipoint(0, 0, 1, 1)));
		Assert.Equal(0.0, Engine.GetLength(Polyline()));
		Assert.Equal(Math.Sqrt(2.0), Engine.GetLength(Polyline(0, 0, 1, 1)), precision);
		Assert.Equal(4.0, Engine.GetLength(Polyline(0, 0, 1, 0, 1, 1, NewPart, 0, 2, 2, 2)), precision);
		Assert.Equal(0.0, Engine.GetLength(Polyline(5, 5, 5, 5, 5, 5)));
		Assert.Equal(0.0, Engine.GetLength(Polygon()));
		Assert.Equal(4.0, Engine.GetLength(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0)));
		// Polygons are NOT automatically closed for length computation:
		Assert.Equal(4.0, Engine.GetLength(Polygon(0, 0, 1, 0, 1, 1, NewPart, 1, 0, 2, 0, 2, 1)));

		var p14 = Polyline(Pt(0, 0), Bez(1, 2, 3, 3), Pt(4, 0));
		var l14 = Engine.GetLength(p14);
		Assert.Equal(5.8299272246, l14, precision);

		// polygon with Bezier segment in 2nd part
		var p15 = Polyline(
			Pt(5, 5), Pt(6, 5), Pt(6, 6), Pt(5, 6), Pt(5, 5), null,
			Pt(0, 0), Bez(1, 2, 3, 3), Pt(4, 0), Pt(0, 0));
		var c15 = Engine.GetLength(p15);
		Assert.Equal(13.8299272246, c15, precision);
	}

	[Fact]
	public void CanGetArea()
	{
		Assert.Equal(0.0, Engine.GetArea(Shape.Null));
		Assert.Equal(0.0, Engine.GetArea(Box()));
		Assert.Equal(1.0, Engine.GetArea(Box(0, 0, 1, 1)));
		Assert.Equal(0.0, Engine.GetArea(Point()));
		Assert.Equal(0.0, Engine.GetArea(Point(1.2, 3.4)));
		Assert.Equal(0.0, Engine.GetArea(Multipoint()));
		Assert.Equal(0.0, Engine.GetArea(Multipoint(0, 0, 1, 1)));
		Assert.Equal(0.0, Engine.GetArea(Polyline()));
		Assert.Equal(0.0, Engine.GetArea(Polyline(0, 0, 1, 1, 2, 0)));

		Assert.Equal(0.0, Engine.GetArea(Polygon()));

		Assert.Equal(1.0, Engine.GetArea(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0)));

		// Polygons are implicitly closed with a straight line for area computation:
		Assert.Equal(1.0, Engine.GetArea(Polygon(0, 0, 1, 0, 1, 1, 0, 1)));

		// Polygon with two disjoint parts:
		Assert.Equal(5.0, Engine.GetArea(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0, NewPart, 2, 2, 4, 2, 4, 4, 2, 4, 2, 2)));

		// Polygon with a hole (orientation is important):
		Assert.Equal(8.0, Engine.GetArea(Polygon(0, 0, 3, 0, 3, 3, 0, 3, 0, 0, NewPart, 1, 1, 1, 2, 2, 2, 2, 1, 1, 1)));

		// Polygon with an "additive hole" (GetArea does not simplify the shape):
		Assert.Equal(10.0, Engine.GetArea(Polygon(0, 0, 3, 0, 3, 3, 0, 3, 0, 0, NewPart, 1, 1, 2, 1, 2, 2, 1, 2, 1, 1)));

		// TODO Polyline/Polygon with non-linear segments! (not yet implemented --> densify? assume straight? full math?)
	}

	[Fact]
	public void CanQueryPoint()
	{
		bool b0 = Engine.QueryPointAlong(null!, 0.5, true, out var p0);
		Assert.False(b0);
		Assert.True(double.IsNaN(p0.X));
		Assert.True(double.IsNaN(p0.Y));

		var l1 = Polyline();
		bool b1 = Engine.QueryPointAlong(l1, 0.5, true, out var p1);
		Assert.False(b1);
		Assert.True(double.IsNaN(p1.X));
		Assert.True(double.IsNaN(p1.Y));

		var l2 = Polyline(0, 0, 1, 1, 2, 0);
		bool b2 = Engine.QueryPointAlong(l2, 0.75, true, out var p2);
		Assert.True(b2);
		Assert.Equal(1.5, p2.X, 10);
		Assert.Equal(0.5, p2.Y, 10);
		// distance before/after polyline
		b2 = Engine.QueryPointAlong(l2, -0.1, true, out p2);
		Assert.False(b2);
		Assert.Equal(l2.CoordsXY.First(), p2);
		b2 = Engine.QueryPointAlong(l2, -0.1, false, out p2);
		Assert.False(b2);
		Assert.Equal(l2.CoordsXY.First(), p2);
		b2 = Engine.QueryPointAlong(l2, 1.1, true, out p2);
		Assert.False(b2);
		Assert.Equal(l2.CoordsXY.Last(), p2);
		b2 = Engine.QueryPointAlong(l2, 3.0, false, out p2);
		Assert.False(b2);
		Assert.Equal(l2.CoordsXY.Last(), p2);

		// Polyline consisting of one Bezier segment
		var l3 = Polyline(Pt(0, 0), Bez(1, 2, 3, 3), Pt(4, 0));
		bool b3 = Engine.QueryPointAlong(l3, 0.5, true, out var p3);
		Assert.True(b3);
		Assert.Equal(2.07954622, p3.X, 5);
		Assert.Equal(1.88589876, p3.Y, 5);
		var s3 = Engine.GetPointAlong(l3, 0.5, true);
		Assert.NotNull(s3);
		Assert.Equal(p3.X, s3.X);
		Assert.Equal(p3.Y, s3.Y);

		// Polyline with Bezier segment in 2nd part
		var l4 = Polyline(Pt(0, -1), Pt(0, +1), null, Pt(0, 0), Bez(1, 2, 3, 3), Pt(4, 0));
		bool b4 = Engine.QueryPointAlong(l4, 0.5, true, out var p4);
		Assert.True(b4);
		Assert.Equal(1.17298292, p4.X, 5);
		Assert.Equal(1.49316019, p4.Y, 5);
		var s4 = Engine.GetPointAlong(l4, 0.5, true);
		Assert.NotNull(s4);
		Assert.Equal(p4.X, s4.X);
		Assert.Equal(p4.Y, s4.Y);

		var l5 = Polyline(Pt(1, 0), Circ(0, 1), Pt(-1, 0), Circ(0, -1), Pt(1, 0));
		bool b5 = Engine.QueryPointAlong(l5, 0.75, true, out var p5);
		Assert.True(b5);
		Assert.Equal(0.0, p5.X, 10);
		Assert.Equal(-1.0, p5.Y, 10);
		b5 = Engine.QueryPointAlong(l5, 0.125, true, out p5);
		Assert.True(b5);
		Assert.Equal(Math.Cos(Math.PI / 4), p5.X, 10);
		Assert.Equal(Math.Sin(Math.PI / 4), p5.Y, 10);
	}

	[Fact]
	public void CanGetCentroid()
	{
		// Centroid computation itself is tested in a CentroidTest.
		// Focus here is on ShapeEngine and Shape classes.

		var c0 = Engine.GetCentroid(Shape.Null);
		Assert.NotNull(c0);
		Assert.True(c0.IsEmpty);

		var c1 = Engine.GetCentroid(Box());
		Assert.NotNull(c1);
		Assert.True(c1.IsEmpty);

		var c2 = Engine.GetCentroid(Box(0, 0, 1, 1));
		Assert.NotNull(c2);
		Assert.False(c2.IsEmpty);
		Assert.Equal(0.5, c2.X);
		Assert.Equal(0.5, c2.Y);

		var c3 = Engine.GetCentroid(Point());
		Assert.NotNull(c3);
		Assert.True(c3.IsEmpty);

		var c4 = Engine.GetCentroid(Point(1.2, 3.4));
		Assert.NotNull(c4);
		Assert.False(c4.IsEmpty);
		Assert.Equal(1.2, c4.X);
		Assert.Equal(3.4, c4.Y);

		var c5 = Engine.GetCentroid(Multipoint());
		Assert.NotNull(c5);
		Assert.True(c5.IsEmpty);

		var c6 = Engine.GetCentroid(Multipoint(0, 0, 1, 1));
		Assert.NotNull(c6);
		Assert.False(c6.IsEmpty);
		Assert.Equal(0.5, c6.X);
		Assert.Equal(0.5, c6.Y);

		// repeated point in multipoint (gets more weight)
		var c7 = Engine.GetCentroid(Multipoint(0, 0, 3, 3, 0, 0));
		Assert.NotNull(c7);
		Assert.False(c7.IsEmpty);
		Assert.Equal(1.0, c7.X);
		Assert.Equal(1.0, c7.Y);

		var c8 = Engine.GetCentroid(Polyline());
		Assert.NotNull(c8);
		Assert.True(c8.IsEmpty);

		var c9 = Engine.GetCentroid(Polyline(0, 0, 1, 1, 2, 0));
		Assert.NotNull(c9);
		Assert.False(c9.IsEmpty);
		Assert.Equal(1.0, c9.X);
		Assert.Equal(0.5, c9.Y);

		var c10 = Engine.GetCentroid(Polygon());
		Assert.NotNull(c10);
		Assert.True(c10.IsEmpty);

		var c11 = Engine.GetCentroid(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0));
		Assert.NotNull(c11);
		Assert.False(c11.IsEmpty);
		Assert.Equal(0.5, c11.X);
		Assert.Equal(0.5, c11.Y);

		// multipart polygon
		var c12 = Engine.GetCentroid(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0, NewPart, 2, 2, 4, 2, 4, 4, 2, 4, 2, 2));
		Assert.NotNull(c12);
		Assert.False(c12.IsEmpty);
		// .5 .5 with weight 1 and 3 3 with weight 4 gives 2.5 2.5
		Assert.Equal(2.5, c12.X);
		Assert.Equal(2.5, c12.Y);

		// polyline with Bezier segment
		var p13 = Polyline(Pt(0, 0), Bez(1, 2, 3, 3), Pt(4, 0));
		var c13 = Engine.GetCentroid(p13);
		Assert.NotNull(c13);
		Assert.False(c13.IsEmpty);
		Assert.Equal(2.0, c13.X);
		Assert.Equal(1.25, c13.Y);

		// polyline with Bezier segment in 2nd part
		var p14 = Polyline(Pt(0, -1), Pt(0, +0), null, Pt(0, 0), Bez(1, 2, 3, 3), Pt(4, 0));
		var c14 = Engine.GetCentroid(p14);
		Assert.NotNull(c14);
		Assert.False(c14.IsEmpty);
		Assert.Equal(1.7071711112, c14.X, precision: 9);
		Assert.Equal(0.9937747223, c14.Y, precision: 9);
	}

	[Fact]
	public void CanGetBox()
	{
		var nullBox = Engine.GetBox(Shape.Null);
		Assert.NotNull(nullBox);
		Assert.True(nullBox.IsEmpty);

		Assert.True(Engine.GetBox(Box()).IsEmpty);

		var boxBox = Engine.GetBox(Box(0, 1, 4, 3));
		Assert.NotNull(boxBox);
		Assert.Equal(0, boxBox.XMin);
		Assert.Equal(1, boxBox.YMin);
		Assert.Equal(4, boxBox.XMax);
		Assert.Equal(3, boxBox.YMax);
		Assert.False(boxBox.IsEmpty);

		// The box of an empty point is empty:
		Assert.True(Engine.GetBox(Point()).IsEmpty);

		// The box of a non-empty point is a box:
		var point = Point(1.2, 3.4);
		var pointBox = Engine.GetBox(point);
		Assert.Equal(point.X, pointBox.XMin);
		Assert.Equal(point.Y, pointBox.YMin);
		Assert.Equal(point.X, pointBox.XMax);
		Assert.Equal(point.Y, pointBox.YMax);
		Assert.False(pointBox.IsEmpty);

		// The box of an empty multipoint is empty:
		Assert.True(Engine.GetBox(Multipoint()).IsEmpty);

		var multipointBox = Engine.GetBox(Multipoint(0, 0, 3, 3, 0, 0));
		Assert.Equal(0, multipointBox.XMin);
		Assert.Equal(0, multipointBox.YMin);
		Assert.Equal(3, multipointBox.XMax);
		Assert.Equal(3, multipointBox.YMax);
		Assert.False(multipointBox.IsEmpty);

		Assert.True(Engine.GetBox(Polyline()).IsEmpty);

		var lineBox = Engine.GetBox(Polyline(0, 0, 1, 1, 2, 0));
		Assert.Equal(0, lineBox.XMin);
		Assert.Equal(0, lineBox.YMin);
		Assert.Equal(2, lineBox.XMax);
		Assert.Equal(1, lineBox.YMax);
		Assert.False(lineBox.IsEmpty);
		Assert.Equal(2.0, lineBox.Width);
		Assert.Equal(1.0, lineBox.Height);

		Assert.True(Engine.GetBox(Polygon()).IsEmpty);

		var polyBox = Engine.GetBox(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0));
		Assert.Equal(0, polyBox.XMin);
		Assert.Equal(0, polyBox.YMin);
		Assert.Equal(1, polyBox.XMax);
		Assert.Equal(1, polyBox.YMax);
		Assert.False(polyBox.IsEmpty);

		// multipart polygon
		var multiBox = Engine.GetBox(Polygon(0, 0, 1, 0, 1, 1, 0, 1, 0, 0, NewPart, 2, 2, 4, 2, 4, 4, 2, 4, 2, 2));
		Assert.Equal(0, multiBox.XMin);
		Assert.Equal(0, multiBox.YMin);
		Assert.Equal(4, multiBox.XMax);
		Assert.Equal(4, multiBox.YMax);
		Assert.False(multiBox.IsEmpty);
	}
	
	[Fact]
	public void CanGetBoundary()
	{
		// The boundary of a point (and a multipoint) is empty:
		var b1 = Engine.GetBoundary(Point(1, 2));
		Assert.True(b1.IsEmpty);
		Assert.IsType<NullShape>(b1);
		var b2 = Engine.GetBoundary(Multipoint(1, 2, 3, 3, 3, 3, 4, 5));
		Assert.True(b2.IsEmpty);
		Assert.IsType<NullShape>(b2);

		// The boundary of a polyline is the set of endpoints, with
		// coincident points that occur an even number of times removed:
		var b3 = Engine.GetBoundary(Polyline(0, 0, 1, 1, 2, 0));
		Assert.False(b3.IsEmpty);
		Assert.IsType<MultipointShape>(b3);
		Assert.Equal(new XY(0, 0), b3.CoordsXY.First());
		Assert.Equal(new XY(2,0), b3.CoordsXY.Last());
		var b4 = Engine.GetBoundary(Polyline(0, 0, 0, 1, 1, 1, 1, 0, 0, 0)); // closed ring
		Assert.True(b4.IsEmpty);
		Assert.IsType<MultipointShape>(b4);
		Assert.Equal(0, b4.NumPoints);
		var b5 = Engine.GetBoundary(Polyline(0, 0, 1, 0, null, 0, 0, 0, 1, null, 0, 0, -1, 0)); // 3arm star
		Assert.False(b5.IsEmpty);
		Assert.IsType<MultipointShape>(b5);
		Assert.Equal(4, b5.NumPoints);
		var b6 = Engine.GetBoundary(Polyline(0, 0, 1, 0, null, 0, 0, 0, 1, null, 0, 0, -1, 0, null, 0, 0, 0, -1)); // 4arm star
		Assert.False(b6.IsEmpty);
		Assert.IsType<MultipointShape>(b6);
		Assert.Equal(4, b6.NumPoints); // sic (even num of coincident points in center cancel out)

		// The boundary of a polygon is the set of its (inner and outer) rings:
		var b7 = Engine.GetBoundary(Polygon(
			Pt(0, 0), Pt(9, 0), Pt(9, 9), Pt(0, 9), Pt(0, 0), null,
			Pt(3, 3), Pt(3, 6), Pt(6, 6), Pt(6, 3), Pt(3, 3), null,
			Pt(10,0), Pt(12,0), Pt(12,2), Pt(10,2), Pt(10,0))); // large square with a hole, small square besides
		Assert.False(b7.IsEmpty);
		Assert.IsType<PolylineShape>(b7);
		Assert.Equal(3, b7.NumParts);

		// The boundary of a box is a polyline with 5 points (closed ring):
		var b8 = Engine.GetBoundary(new BoxShape(ShapeFlags.None, 0, 0, 1, 1));
		Assert.False(b8.IsEmpty);
		Assert.IsType<PolylineShape>(b8);
		Assert.Equal(5, b8.NumPoints);
		Assert.Equal(1, b8.NumParts);

		// The boundary of empty geometries is empty (but of the proper type):
		var b9 = Engine.GetBoundary(Shape.Null);
		Assert.True(b9.IsEmpty);
		Assert.IsType<NullShape>(b9);
		b9 = Engine.GetBoundary(Point());
		Assert.True(b9.IsEmpty);
		Assert.IsType<NullShape>(b9);
		b9 = Engine.GetBoundary(Multipoint());
		Assert.True(b9.IsEmpty);
		Assert.IsType<NullShape>(b9);
		b9 = Engine.GetBoundary(Polyline());
		Assert.True(b9.IsEmpty);
		Assert.IsType<MultipointShape>(b9);
		b9 = Engine.GetBoundary(Polygon());
		Assert.True(b9.IsEmpty);
		Assert.IsType<PolylineShape>(b9);

		// The boundary of null is null (and not an error):
		Assert.Null(Engine.GetBoundary((Shape)null!));
	}

	[Fact]
	public void SelfCheckCanCollect()
	{
		Collect([], out var xys0, out var parts0);
		Assert.Empty(xys0);
		Assert.Single(parts0);
		Assert.Equal(0, parts0[0]); // one empty part

		Collect([1, 2], out var xys1, out var parts1);
		Assert.Single(xys1);
		Assert.Equal(new XY(1,2), xys1[0]);
		Assert.Single(parts1);
		Assert.Equal(1, parts1[0]);

		Collect([1, 2, 3, 4, NewPart, 5, 6, 7, 8], out var xys2, out var parts2);
		Assert.Equal(4, xys2.Count);
		Assert.Equal(new XY(1, 2), xys2[0]);
		Assert.Equal(new XY(3, 4), xys2[1]);
		Assert.Equal(new XY(5, 6), xys2[2]);
		Assert.Equal(new XY(7, 8), xys2[3]);
		Assert.Equal(2, parts2.Count);
		Assert.Equal(2, parts2[0]);
		Assert.Equal(2, parts2[1]);

		// empty parts:
		Collect([NewPart, 1, 2, NewPart, NewPart, 3, 4, NewPart], out var xys3, out var parts3);
		Assert.Equal(2, xys3.Count);
		Assert.Equal(new XY(1, 2), xys3[0]);
		Assert.Equal(new XY(3, 4), xys3[1]);
		Assert.Equal(5, parts3.Count);
		Assert.Equal(0, parts3[0]);
		Assert.Equal(1, parts3[1]);
		Assert.Equal(0, parts3[2]);
		Assert.Equal(1, parts3[3]);
		Assert.Equal(0, parts3[4]);
	}

	[Fact]
	public void SelfCheckCanCollectCurved()
	{
		Collect([], out var xys0, out var curves0, out var parts0);
		Assert.Empty(xys0);
		Assert.Empty(curves0);
		Assert.Single(parts0);
		Assert.Equal(0, parts0[0]); // one empty part

		// one part: (1,2)--(3,4)..(5,6,7,8)..(9,0)
		Collect([1,2,Pt(3,4),Bez(5,6,7,8),9,0], out var xys1, out var curves1, out var parts1);
		Assert.Equal(3, xys1.Count);
		Assert.Equal(new XY(1,2), xys1[0]);
		Assert.Single(curves1);
		Assert.Equal(1, curves1[0].SegmentIndex);
		Assert.IsType<CubicBezierModifier>(curves1[0]);
		Assert.Single(parts1);
		Assert.Equal(3, parts1[0]);

		Collect([Pt(1,1),Pt(2,2),null,double.NaN,Pt(3,3),Bez(4,4,5,5),Pt(6,6),Bez(7,7,8,8),Pt(9,9)], out var xys2, out var curves2, out var parts2);
		Assert.Equal(5, xys2.Count);
		Assert.Equal(new XY(1, 1), xys2[0]);
		Assert.Equal(new XY(2, 2), xys2[1]);
		Assert.Equal(new XY(3, 3), xys2[2]);
		Assert.Equal(new XY(6, 6), xys2[3]);
		Assert.Equal(new XY(9, 9), xys2[4]);
		Assert.Equal(2, curves2.Count);
		Assert.Equal(2, curves2[0].SegmentIndex);
		Assert.IsType<CubicBezierModifier>(curves2[0]);
		Assert.Equal(3, curves2[1].SegmentIndex);
		Assert.IsType<CubicBezierModifier>(curves2[1]);
		Assert.Equal(3, parts2.Count);
		Assert.Equal(2, parts2[0]);
		Assert.Equal(0, parts2[1]);
		Assert.Equal(3, parts2[2]);

		// one part: (1,0) half circle through (0,1) to (-1,0) half circle through (0,-1) back to (1,0)
		Collect([Pt(1,0), Circ(0,1), Pt(-1,0), Circ(0,-1), Pt(1,0)], out var xys3, out var curves3, out _);
		Assert.Equal(3, xys3.Count);
		Assert.Equal(2, curves3.Count);
		Assert.Equal(0, curves3[0].SegmentIndex);
		Assert.IsType<CircularArcModifier>(curves3[0]);
		Assert.Equal(1, curves3[1].SegmentIndex);
		Assert.IsType<CircularArcModifier>(curves3[1]);
	}

	#region Test shape factory

	private static PointShape Point()
	{
		return new PointShape(double.NaN, double.NaN);
	}

	private static PointShape Point(double x, double y)
	{
		return new PointShape(x, y);
	}

	private static BoxShape Box()
	{
		return new BoxShape(ShapeFlags.None, double.NaN, double.NaN, double.NaN, double.NaN);
	}

	private static BoxShape Box(double xmin, double ymin, double xmax, double ymax)
	{
		return new BoxShape(ShapeFlags.None, xmin, ymin, xmax, ymax);
	}

	private static MultipointShape Multipoint()
	{
		return new MultipointShape(ShapeFlags.None, Array.Empty<XY>());
	}

	private static MultipointShape Multipoint(params double[] coords)
	{
		if (coords is null)
			throw new ArgumentNullException(nameof(coords));
		if (coords.Length % 2 != 0)
			throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
		var xys = new XY[coords.Length / 2];
		for (int i = 0; i < xys.Length; i++)
		{
			xys[i] = new XY(coords[i * 2], coords[i * 2 + 1]);
		}
		return new MultipointShape(ShapeFlags.None, xys);
	}

	private static PolylineShape Polyline()
	{
		return new PolylineShape(ShapeFlags.None, Array.Empty<XY>());
	}

	/// <param name="coords">Alternating x and y coordinate values;
	/// <see cref="double.NaN"/> starts a new part</param>
	private static PolylineShape Polyline(params double[] coords)
	{
		Collect(coords, out var xys, out var parts);

		return new PolylineShape(ShapeFlags.None, xys, partVertexCounts: parts);
	}

	/// <param name="coords">Alternating x and y coordinate values, or <see cref="XY"/>
	/// pairs, optionally interspersed with <see cref="Bezier"/> segment modifiers;
	/// NaN or null start a new part</param>
	private static PolylineShape Polyline(params object?[] coords)
	{
		Collect(coords, out var xys, out var curves, out var parts);

		return new PolylineShape(ShapeFlags.None, xys, null, null, null, parts, curves);
	}

	private static PolygonShape Polygon()
	{
		return new PolygonShape(ShapeFlags.None, Array.Empty<XY>());
	}

	/// <param name="coords">Alternating x and y coordinate values;
	/// <see cref="double.NaN"/> starts a new part</param>
	private static PolygonShape Polygon(params double[] coords)
	{
		Collect(coords, out var xys, out var parts);

		return new PolygonShape(ShapeFlags.None, xys, partVertexCounts: parts);
	}

	private static PolygonShape Polygon(params object?[] coords)
	{
		Collect(coords, out var xys, out var curves, out var parts);

		return new PolygonShape(ShapeFlags.None, xys, null, null, null, parts, curves);
	}

	private static double NewPart => double.NaN;

	private static void Collect(double[] coords, out List<XY> xys, out List<int> parts)
	{
		if (coords is null)
			throw new ArgumentNullException(nameof(coords));

		double? x = null;
		xys = new List<XY>();
		parts = new List<int>();
		var tally = 0;

		foreach (var value in coords)
		{
			if (double.IsNaN(value))
			{
				// start new part

				if (x.HasValue)
				{
					throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
				}

				parts.Add(xys.Count - tally);
				tally = xys.Count;
			}
			else if (x is null)
			{
				x = value;
			}
			else
			{
				xys.Add(new XY(x.Value, value));
				x = null;
			}
		}

		if (x.HasValue)
		{
			throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
		}

		parts.Add(xys.Count - tally);
	}

	private static XY Pt(double x, double y) => new(x, y);

	private static Bezier Bez(double c1X, double c1Y, double c2X, double c2Y) => new(c1X, c1Y, c2X, c2Y);

	private static Circular Circ(double interiorX, double interiorY)
	{
		double d1 = interiorX, d2 = interiorY;
		int flags = 128; // the "DefinedIP" flag
		return new Circular(d1, d2, flags);
	}

	private static void Collect(object?[] coords, out List<XY> xys, out List<SegmentModifier> curves, out List<int> parts)
	{
		if (coords is null)
			throw new ArgumentNullException(nameof(coords));
		// coords is an array of double coordinates (in pairs) and XY structs and segment modifiers in a meaningful sequence

		double? x = null;
		xys = new List<XY>();
		curves = new List<SegmentModifier>();
		parts = new List<int>(); // point (not seg) counts per part
		var tally = 0;

		foreach (var item in coords)
		{
			if (item is XY xy)
			{
				if (x.HasValue)
					throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
				xys.Add(xy);
			}
			else if (item is double or int or float)
			{
				var coordinate = Convert.ToDouble(item);
				if (double.IsNaN(coordinate))
				{   // start new part (but not between the coordinates of a point):
					if (x.HasValue)
						throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
					parts.Add(xys.Count - tally);
					tally = xys.Count;
				}
				else if (x is null)
				{
					x = coordinate;
				}
				else
				{
					xys.Add(new XY(x.Value, coordinate));
					x = null;
				}
			}
			else if (item is Bezier bezier)
			{
				int segmentIndex = xys.Count - 1;
				if (segmentIndex < 0)
					throw new ArgumentException("Cannot begin with a segment modifier");
				if (curves.Count > 0 && segmentIndex == curves.Last().SegmentIndex)
					throw new ArgumentException("Cannot have consecutive segment modifiers");
				curves.Add(new CubicBezierModifier(segmentIndex, bezier.C1X, bezier.C1Y, bezier.C2X, bezier.C2Y));
			}
			else if (item is Circular circular)
			{
				int segmentIndex = xys.Count - 1;
				if (segmentIndex < 0)
					throw new ArgumentException("Cannot begin with a segment modifier");
				if (curves.Count > 0 && segmentIndex == curves.Last().SegmentIndex)
					throw new ArgumentException("Cannot have consecutive segment modifiers");
				curves.Add(new CircularArcModifier(segmentIndex, circular.D1, circular.D2, circular.Flags));
			}
			else if (item is null)
			{
				if (x.HasValue) throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
				parts.Add(xys.Count - tally);
				tally = xys.Count;
			}
			else
			{
				throw new ArgumentException("Invalid argument sequence", nameof(coords));
			}
		}

		if (x.HasValue)
			throw new ArgumentException("Coordinates must be in pairs of X and Y", nameof(coords));
		parts.Add(xys.Count - tally);
	}

	private record Bezier(double C1X, double C1Y, double C2X, double C2Y);

	private record Circular(double D1, double D2, int Flags);

	#endregion
}
