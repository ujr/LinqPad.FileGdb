using FileGDB.Core.Geometry;

namespace FileGDB.Core.Shapes;

public abstract class SegmentModifier
{
	public int SegmentIndex { get; private set; }
	public abstract int CurveType { get; }

	protected SegmentModifier(int segmentIndex)
	{
		SegmentIndex = segmentIndex;
	}

	internal SegmentModifier Clone(int segmentIndex)
	{
		var copy = (SegmentModifier) MemberwiseClone();
		copy.SegmentIndex = segmentIndex;
		return copy;
	}

	public abstract XY GetPoint(XY startXY, XY endXY, double distance, bool asRatio);

	public abstract double GetLength(XY startXY, XY endXY);

	public abstract XY GetCentroid(XY startXY, XY endXY);

	public abstract void AddBoundingBox(XY startXY, XY endXY, BoundingBox box);

	public abstract int GetShapeBufferSize();

	public int WriteShapeBuffer(byte[] bytes, int offset)
	{
		int startOffset = offset;
		offset += ShapeBuffer.WriteInt32(SegmentIndex, bytes, offset);
		offset += ShapeBuffer.WriteInt32(CurveType, bytes, offset);
		offset += WriteShapeBufferCore(bytes, offset);
		return offset - startOffset;
	}

	protected abstract int WriteShapeBufferCore(byte[] bytes, int offset);
}
