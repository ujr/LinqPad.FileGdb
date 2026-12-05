using System;

namespace FileGDB.Core.Geometry;

public static class CircularArc
{
	// Preferred parameters: center, radius, start angle, sweep angle

	//public static XY Normal() => throw new NotImplementedException();
	//public static XY Tangent() => throw new NotImplementedException();

	/// <returns>Length of a circular arc with given <paramref name="radius"/>
	/// and central angle <paramref name="sweepAngle"/> (in radians)</returns>
	public static double ArcLength(double radius, double sweepAngle)
	{
		var r = Math.Max(radius, 0.0);
		var a = Math.Abs(sweepAngle);
		return r * a;
	}

	/// <summary>
	/// Centroid of the circular arc defined by the given
	/// <paramref name="center"/>, <paramref name="radius"/>, and
	/// <paramref name="startAngle"/> and <paramref name="sweepAngle"/>
	/// (in radians, counterclockwise).
	/// </summary>
	public static XY Centroid(XY center, double radius, double startAngle, double sweepAngle)
	{
		const double eps = 1E-9;

		var theta = 0.5 * sweepAngle;
		var azimuth = startAngle + 0.5 * sweepAngle;
		//var theta = 0.5 * (endRad - startRad);
		//var azimuth = 0.5 * (startRad + endRad);
		var d = Math.Abs(theta) < eps ? 1.0 : Math.Sin(theta) / theta;
		d *= radius;
		var cx = center.X + d * Math.Cos(azimuth);
		var cy = center.Y + d * Math.Sin(azimuth);
		return new XY(cx, cy);
	}

	/// <summary>
	/// Bounding box of the circular arc from <paramref name="a"/>
	/// through <paramref name="m"/> to <paramref name="b"/>.
	/// Degenerate cases (collinear or identical points) and
	/// empty points are handled sensibly (see comments in code).
	/// </summary>
	public static BoundingBox BoundingBox(XY a, XY m, XY b)
	{
		// Inspired by Konstantinos's answer on StackOverflow:
		// https://stackoverflow.com/questions/77798747/how-to-calculate-the-bounding-box-of-an-arc
		// Explanation: the three given points are certainly in the bounding box;
		// the cardinal points (E,N,W,S) may also be part of the bounding box if
		// they lie on the same side of the line AB as M is; use the signed area
		// as a robust "left-of" test, and compare them using multiplication
		// (positive if same sign, negative if different sign, zero or NaN for
		// degenerate cases); cardinal points on the same side of AB as M will
		// grow the bounding box.
		//
		// Degenerate cases are implicitly handled correctly:
		// (1) collinear points: bbox of the points
		// (2) three identical points: bbox of the point
		// (3) empty points are excluded from bbox computation
		// (4) all points empty: empty bbox

		var box = new BoundingBox();

		// Compute center and radius of the circumcircle of AMB:

		var r = Circumcircle(a, m, b, out var center);

		// given three circle points are certainly in the arc's bounding box:
		box.Add(a.X, a.Y);
		box.Add(m.X, m.Y);
		box.Add(b.X, b.Y);

		// Circle's cardinal points (E,N,W,S) enlarge the bbox
		// if they're on the same side of the line AB as M is:

		var e = new XY(center.X + r, center.Y);
		var n = new XY(center.X, center.Y + r);
		var w = new XY(center.X - r, center.Y);
		var s = new XY(center.X, center.Y - r);

		var abm = SignedArea2(a, b, m);
		var abe = SignedArea2(a, b, e);
		var abn = SignedArea2(a, b, n);
		var abw = SignedArea2(a, b, w);
		var abs = SignedArea2(a, b, s);

		// Prefer abm*abe>0 over Sign(abm)==Sign(abe) to avoid
		// special case sign 0 and the exception for NaN:

		if (abm * abe > 0) box.Add(e.X, e.Y);
		if (abm * abn > 0) box.Add(n.X, n.Y);
		if (abm * abw > 0) box.Add(w.X, w.Y);
		if (abm * abs > 0) box.Add(s.X, s.Y);

		return box;
	}

	/// <summary>
	/// The angle at <paramref name="center"/> between
	/// <paramref name="start"/> and <paramref name="end"/>.
	/// The angle is measured counter-clockwise (ccw) or
	/// clockwise (cw) as specified by <param name="wantCW"/>.
	/// </summary>
	/// <returns>The central angle, between 0 (inclusive) and 2 pi (exclusive)</returns>
	public static double CentralAngle(XY start, XY center, XY end, bool wantCW = false)
	{
		var a = start - center;
		var b = end - center;
		var dot = a.X * b.X + a.Y * b.Y;
		var arg = dot / a.Magnitude / b.Magnitude;
		arg = Math.Max(-1, Math.Min(1, arg)); // clamp to -1..1
		var angle = Math.Acos(arg);
		bool isCW = SignedArea2(center, start, end) < 0;
		const double twoPi = 2.0 * Math.PI;
		return isCW != wantCW ? twoPi - angle : angle;
		// TODO treat start==end as zero (not full circle)

		// Alternative approach using atan2:
		//var startAngle = Math.Atan2(a.Y, a.X);
		//var endAngle = Math.Atan2(b.Y, b.X);
		//if (!wantCW && endAngle < startAngle)
		//	endAngle += 2.0 * Math.PI;
		//if (wantCW && endAngle > startAngle)
		//	endAngle -= 2.0 * Math.PI;
		//return endAngle - startAngle;
	}

	/// <summary>
	/// Compute the radius of the circumcircle of the given triangle,
	/// using the formula R = a*b*c/4A where a,b,c are the lengths of
	/// the sides and A is the area of the triangle.
	/// </summary>
	public static double CircumcircleRadius(XY p0, XY p1, XY p2)
	{
		var a = (p0 - p1).Magnitude;
		var b = (p1 - p2).Magnitude;
		var c = (p2 - p0).Magnitude;
		var area2 = Math.Abs((p1.X - p0.X) * (p2.Y - p0.Y) - (p2.X - p0.X) * (p1.Y - p0.Y));
		return a * b * c / area2 / 2;
	}

	/// <summary>
	/// Given three points, compute center and radius of the circumcircle.
	/// </summary>
	/// <param name="a">Point on circle</param>
	/// <param name="b">Point on circle</param>
	/// <param name="c">Point on circle</param>
	/// <param name="center">Center of circumcircle</param>
	/// <returns>Radius of circumcircle</returns>
	/// <remarks>For collinear points the circumcircle does not exist:
	/// return an empty center point and an infinite radius.</remarks>
	public static double Circumcircle(XY a, XY b, XY c, out XY center)
	{
		// Following a solution described on StackOverflow:
		// https://stackoverflow.com/questions/52990094/calculate-circle-given-3-points-code-explanation
		// Less computation and better results (less round-off) than my old solution below

		var aux = b.X * b.X + b.Y * b.Y;
		var ab = (a.X * a.X + a.Y * a.Y - aux) / 2;
		var bc = (aux - c.X * c.X - c.Y * c.Y) / 2;
		var det = (a.X - b.X) * (b.Y - c.Y) - (b.X - c.X) * (a.Y - b.Y);

		if (Math.Abs(det) < 1e-10)
		{
			center = XY.Empty;
			return double.PositiveInfinity;
		}

		double cx = (ab * (b.Y - c.Y) - bc * (a.Y - b.Y)) / det;
		double cy = ((a.X - b.X) * bc - (b.X - c.X) * ab) / det;

		double radius = Math.Sqrt((cx - a.X) * (cx - a.X) + (cy - a.Y) * (cy - a.Y));

		center = new XY(cx, cy);
		return radius;
	}

	/// <summary>
	/// Given three points, compute center and radius of the circumcircle.
	/// </summary>
	/// <param name="a">Point on circle</param>
	/// <param name="b">Point on circle</param>
	/// <param name="c">Point on circle</param>
	/// <param name="center">Center of circumcircle</param>
	/// <returns>Radius of circumcircle</returns>
	/// <remarks>For collinear points the circumcircle does not exist:
	/// return an empty center point and an infinite radius.</remarks>
	[Obsolete("Use the other method here; this one is less precise")]
	public static double CircumcircleOld(XY a, XY b, XY c, out XY center)
	{
		// The circle with radius r and center o is given by
		//    (x - o.X)^2 + (y - o.Y)^2 == r^2
		// Plug in the three points a, b, c
		//    (a.X - o.X)^2 + (a.Y - o.Y)^2 == r^2
		//    (b.X - o.X)^2 + (b.Y - o.Y)^2 == r^2
		//    (c.X - o.X)^2 + (c.Y - o.Y)^2 == r^2
		// and solve for o.X, o.Y, r (I did so using Mathics)
		// to get the formula implemented below:

		var aX = a.X;
		var aY = a.Y;
		var bX = b.X;
		var bY = b.Y;
		var cX = c.X;
		var cY = c.Y;

		var nx = aX * aX * bY
				 - aX * aX * cY
				 + aY * aY * bY
				 - aY * aY * cY
				 - aY * bX * bX
				 - aY * bY * bY
				 + aY * cX * cX
				 + aY * cY * cY
				 + bX * bX * cY
				 + bY * bY * cY
				 - bY * cX * cX
				 - bY * cY * cY;

		var ny = aX * aX * bX
				 - aX * aX * cX
				 - aX * bX * bX
				 - aX * bY * bY
				 + aX * cX * cX
				 + aX * cY * cY
				 + aY * aY * bX
				 - aY * aY * cX
				 + bX * bX * cX
				 - bX * cX * cX
				 - bX * cY * cY
				 + bY * bY * cX;

		var d = aX * bY - aX * cY - aY * bX + aY * cX + bX * cY - bY * cX;

		center = new XY(nx / d / 2, -ny / d / 2);

		var r1 = aX * aX - 2 * aX * bX + aY * aY - 2 * aY * bY + bX * bX + bY * bY;
		var r2 = aX * aX - 2 * aX * cX + aY * aY - 2 * aY * cY + cX * cX + cY * cY;
		var r3 = bX * bX - 2 * bX * cX + bY * bY - 2 * bY * cY + cX * cX + cY * cY;

		return Math.Abs(Math.Sqrt(r1 * r2 * r3) / d / 2); // radius
	}

	/// <returns>Twice the signed area of the triangle a,b,c</returns>
	/// <remarks>Useful as a left-of test: the area is positive
	/// iff c is left of the line through a and b</remarks>
	private static double SignedArea2(XY a, XY b, XY c)
	{
		return (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
	}
}
