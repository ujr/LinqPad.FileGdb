using System;
using FileGDB.Core.Geometry;

namespace FileGDB.Core.Shapes;

public class CircularArcModifier : SegmentModifier
{
	public override int CurveType => (int)SegmentType.CircularArc;

	public double D1 { get; } // center point X | start angle
	public double D2 { get; } // center point Y | end angle
	public int Flags { get; } // see ext shp buf fmt

	public CircularArcModifier(int segmentIndex, double d1, double d2, int flags)
		: base(segmentIndex)
	{
		D1 = d1;
		D2 = d2;
		Flags = flags;
	}

	public override int GetShapeBufferSize()
	{
		return 4 + 4 + 8 + 8 + 4; // index, type, 2 doubles, flags
	}

	public bool IsEmpty => (Flags & 1) != 0; // bit 0, the arc is undefined
	public bool IsCCW => (Flags & 8) != 0; // bit 3, the arc is in ccw direction
	public bool IsMinor => (Flags & 16) != 0; // bit 4, central angle <= pi
	public bool IsLine => (Flags & 32) != 0; // bit 5, only SP and EP are defined (infinite radius)
	public bool IsPoint => (Flags & 64) != 0; // bit 6, CP, SP, EP are identical; angles are stored instead of CP
	public bool DefinedIP => (Flags & 128) != 0; // bit 7, interior point; ...
	// arcs persisted with 9.2 persist endpoints + one interior point, rather than
	// endpoints and center point so that the arc shape can be recovered after
	// projecting to another spatial reference and back again; point arcs still
	// replace the center point with SA and CA

	/// <summary>
	/// Given the segment's start and end points, compute the arc's
	/// standard parameters: center, radius, start, and sweep angle.
	/// Angles are in radians, measuring ccw, <paramref name="startAngle"/>
	/// is from positive X axis.
	/// </summary>
	private void GetParameters(
		XY startXY, XY endXY, out XY centerXY, out double radius, out double startAngle, out double sweepAngle, out XY interiorXY)
	{
		bool wantCW = !IsCCW;

		if (DefinedIP)
		{
			if (IsLine && startXY != endXY)
			{
				// startAngle = centralAngle = endAngle = 0.0
				// centerXY, radius = 0.5*(startXY+endXY), 1.0 (?)
				// isMinor = true
				centerXY = (startXY + endXY) / 2.0; // unsure, rather empty?
				radius = 1.0; // unsure, rather +inf?
				startAngle = 0.0;
				sweepAngle = 0.0;
				interiorXY = (startXY + endXY) / 2.0;
			}
			else
			{
				interiorXY = new XY(D1, D2);
				radius = GetCircleFromInteriorPoint(startXY, interiorXY, endXY, out centerXY);
				startAngle = (startXY - centerXY).Angle;
				sweepAngle = CentralAngle(startXY, centerXY, endXY, wantCW);
			}
		}
		else
		{
			centerXY = new XY(D1, D2);
			radius = GetRadius(startXY, centerXY, endXY);
			startAngle = (startXY - centerXY).Angle;
			sweepAngle = CentralAngle(startXY, centerXY, endXY, wantCW);
			interiorXY = GetMidpoint(startXY, centerXY, endXY, wantCW);
		}
	}

	public override XY GetPoint(XY startXY, XY endXY, double distance, bool asRatio)
	{
		if (IsEmpty || startXY.IsEmpty || endXY.IsEmpty)
		{
			return new XY(double.NaN, double.NaN);
		}

		GetParameters(startXY, endXY, out var centerXY, out var radius, out var startAngle, out var sweepAngle, out _);

		if (!asRatio)
		{
			var length = CircularArc.ArcLength(radius, sweepAngle);

			distance /= length;
		}

		distance = Math.Clamp(distance, 0.0, 1.0);

		var angle = startAngle + distance * sweepAngle;
		var dir = new XY(Math.Cos(angle), Math.Sin(angle));
		return centerXY + dir * radius;
	}

	public override double GetLength(XY startXY, XY endXY)
	{
		if (IsEmpty)
		{
			return 0.0;
		}

		bool isPoint = IsPoint;
		bool isLine = IsLine;

		if (isPoint && startXY != endXY)
		{
			isPoint = false;
			isLine = true;
		}
		if (isLine && startXY == endXY)
		{
			isPoint = true;
			isLine = false;
		}

		if (isPoint)
		{
			// startAngle, centralAngle, endAngle = D1, D2, D1+D2
			// centerXY, radius = startXY, 0.0 (or 2pi?)
			// isMinor = Math.Abs(centralAngle) <= Math.PI
			return 0.0; // TODO unsure
		}

		if (isLine)
		{
			var dx = startXY.X - endXY.X;
			var dy = startXY.Y - endXY.Y;
			return Math.Sqrt(dx * dx + dy * dy);
		}

		GetParameters(startXY, endXY, out _, out var radius, out _, out var sweepAngle, out _);
		return Math.Abs(radius * sweepAngle);

		//XY centerXY;
		//double radius;
		//double centralAngle;
		//bool wantCW = !IsCCW;
		//
		//if (DefinedIP)
		//{
		//	if (isLine)
		//	{
		//		// startAngle = centralAngle = endAngle = 0.0
		//		// centerXY, radius = 0.5*(startXY+endXY), 1.0 (?)
		//		// isMinor = true
		//		centralAngle = 0.0;
		//		radius = 1.0; // unsure
		//	}
		//	else
		//	{
		//		var interiorXY = new XY(D1, D2);
		//		radius = GetCircleFromInteriorPoint(startXY, interiorXY, endXY, out centerXY);
		//		centralAngle = CentralAngle(startXY, centerXY, endXY, wantCW);
		//	}
		//}
		//else
		//{
		//	centerXY = new XY(D1, D2);
		//	radius = GetRadius(startXY, centerXY, endXY);
		//	centralAngle = CentralAngle(startXY, centerXY, endXY, wantCW);
		//}
		//
		//return Math.Abs(radius * centralAngle);
	}

	public override XY GetCentroid(XY startXY, XY endXY)
	{
		GetParameters(startXY, endXY, out var centerXY, out var radius, out var startAngle, out var sweepAngle, out _);
		return CircularArc.Centroid(centerXY, radius, startAngle, sweepAngle);
	}

	public override void AddBoundingBox(XY startXY, XY endXY, BoundingBox box)
	{
		if (box is null) throw new ArgumentNullException(nameof(box));
		GetParameters(startXY, endXY, out _, out _, out _, out _, out var midXY);
		var bbox = CircularArc.BoundingBox(startXY, midXY, endXY);
		box.Add(bbox);
	}

	private static double GetRadius(XY start, XY center, XY end)
	{
		var r1 = (start - center).Magnitude;
		var r2 = (end - center).Magnitude;
		return (r1 + r2) / 2.0; // average
	}

	private static double GetCircleFromInteriorPoint(XY start, XY interior, XY end, out XY center)
	{
		if (start == end)
		{
			center = 0.5 * (start + interior);
			return GetRadius(start, center, end);
		}

		return CircularArc.Circumcircle(start, interior, end, out center);
	}

	private static XY GetMidpoint(XY start, XY center, XY end, bool clockwise = false)
	{
		var s = start - center;
		var e = end - center;
		var rs = Math.Sqrt(s.X * s.X + s.Y * s.Y);
		var re = Math.Sqrt(e.X * e.X + e.Y * e.Y);
		// take average (but should be the same within tolerance):
		var r = (rs + re) / 2.0;
		// azimuths of start and end relative to center:
		var aStart = Math.Atan2(s.Y, s.X);
		var aEnd = Math.Atan2(e.Y, e.X);
		var sweep = clockwise ? aStart - aEnd : aEnd - aStart;
		const double twoPi = 2.0 * Math.PI;
		sweep %= twoPi;
		var half = sweep / 2;
		var aMid = clockwise ? aStart - half : aStart + half;
		var m = new XY(Math.Cos(aMid), Math.Sin(aMid));
		return center + r * m;
	}

	private static double CentralAngle(XY start, XY center, XY end, bool wantCW)
	{
		if (start == end)
		{
			// special case: assume full circle (not empty)
			return wantCW ? -2.0 * Math.PI : 2.0 * Math.PI;
		}

		return CircularArc.CentralAngle(start, center, end, wantCW);
	}

	protected override int WriteShapeBufferCore(byte[] bytes, int offset)
	{
		ShapeBuffer.WriteDouble(D1, bytes, offset + 0);
		ShapeBuffer.WriteDouble(D2, bytes, offset + 8);
		ShapeBuffer.WriteInt32(Flags, bytes, offset + 16);
		return 8 + 8 + 4;
	}
}
