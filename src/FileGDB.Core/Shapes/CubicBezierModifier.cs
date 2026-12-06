using System;
using FileGDB.Core.Geometry;

namespace FileGDB.Core.Shapes;

public class CubicBezierModifier : SegmentModifier
{
	public override int CurveType => (int)SegmentType.CubicBezier;

	public double ControlPoint1X { get; }
	public double ControlPoint1Y { get; }
	public double ControlPoint2X { get; }
	public double ControlPoint2Y { get; }

	public CubicBezierModifier(int segmentIndex, double cp1X, double cp1Y, double cp2X, double cp2Y)
		: base(segmentIndex)
	{
		ControlPoint1X = cp1X;
		ControlPoint1Y = cp1Y;
		ControlPoint2X = cp2X;
		ControlPoint2Y = cp2Y;
	}

	public override int GetShapeBufferSize()
	{
		return 4 + 4 + 4 * 8; // index, type, 4 doubles
	}

	public override XY GetPoint(XY startXY, XY endXY, double distance, bool asRatio)
	{
		if (startXY.IsEmpty || endXY.IsEmpty)
		{
			return new XY(double.NaN, double.NaN);
		}

		var p1 = new XY(ControlPoint1X, ControlPoint1Y);
		var p2 = new XY(ControlPoint2X, ControlPoint2Y);

		var length = CubicBezier.ArcLength(startXY, p1, p2, endXY);

		if (asRatio)
		{
			distance *= length;
		}

		distance = Math.Clamp(distance, 0.0, length);

		var t = CubicBezier.ArcTime(startXY, p1, p2, endXY, distance);

		return CubicBezier.Compute(startXY, p1, p2, endXY, t);
	}

	public override double GetLength(XY startXY, XY endXY)
	{
		var p1 = new XY(ControlPoint1X, ControlPoint1Y);
		var p2 = new XY(ControlPoint2X, ControlPoint2Y);
		return CubicBezier.ArcLength(startXY, p1, p2, endXY);
	}

	public override XY GetCentroid(XY startXY, XY endXY)
	{
		var p1 = new XY(ControlPoint1X, ControlPoint1Y);
		var p2 = new XY(ControlPoint2X, ControlPoint2Y);
		return CubicBezier.Centroid(startXY, p1, p2, endXY);
	}

	public override void AddBoundingBox(XY startXY, XY endXY, BoundingBox box)
	{
		if (box is null)
			throw new ArgumentNullException(nameof(box));

		var cp1 = new XY(ControlPoint1X, ControlPoint1Y);
		var cp2 = new XY(ControlPoint2X, ControlPoint2Y);
		var bbox = CubicBezier.BoundingBox(startXY, cp1, cp2, endXY);
		box.Add(bbox);
	}

	protected override int WriteShapeBufferCore(byte[] bytes, int offset)
	{
		ShapeBuffer.WriteDouble(ControlPoint1X, bytes, offset + 0);
		ShapeBuffer.WriteDouble(ControlPoint1Y, bytes, offset + 8);
		ShapeBuffer.WriteDouble(ControlPoint2X, bytes, offset + 16);
		ShapeBuffer.WriteDouble(ControlPoint2Y, bytes, offset + 24);
		return 4 * 8;
	}
}
