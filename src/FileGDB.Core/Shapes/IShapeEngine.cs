using FileGDB.Core.Geometry;

namespace FileGDB.Core.Shapes;

public interface IShapeEngine
{
	double GetLength(Shape shape);

	double GetArea(Shape shape);

	/// <summary>Compute the centroid of the given shape</summary>
	/// <returns>True if centroid was computed, false if shape has
	/// no centroid (e.g. because it is empty)</returns>
	bool QueryCentroid(Shape shape, out XY centroid);

	/// <summary>Compute the centroid of the given shape</summary>
	/// <returns>The centroid of the given shape, or an empty point
	/// if the shape has no centroid (e.g. because it is empty)</returns>
	/// <remarks>The centroid is purely 2D, thus no Z, no M, no ID,
	/// regardless of the input <paramref name="shape"/>.</remarks>
	PointShape GetCentroid(Shape shape);

	/// <summary>Compute and add the bounding box of the given shape</summary>
	/// <returns>True if the bounding box was computed and added, false if
	/// the shape has no bounding box (e.g. because it is empty)</returns>
	bool QueryBox(Shape shape, BoundingBox box);

	/// <summary>Compute the bounding box of the given shape</summary>
	/// <returns>The bounding box of the given shape, or an empty box
	/// if the shape has no bounding box (e.g. because it is empty)</returns>
	/// <remarks>The bounding box is purely 2D, thus no Z, no M, no ID,
	/// regardless of the input <paramref name="shape"/>.</remarks>
	BoxShape GetBox(Shape shape);

	Shape GetBoundary(Shape shape);
	PolylineShape GetBoundary(BoxShape box);
	PolylineShape GetBoundary(PolygonShape polygon);
	MultipointShape GetBoundary(PolylineShape polyline);

	/// <summary>Compute the point some distance along a polyline</summary>
	/// <remarks>No extrapolation: if the given distance is before or after
	/// the polyline, the result will be at its start or end point. The
	/// given distance is either a ratio of the total length, or in the
	/// same units as the polyline's coordinates.</remarks>
	/// <returns>A new point shape</returns>
	PointShape GetPointAlong(PolylineShape polyline, double distance, bool asRatio);

	/// <summary>Compute the point some distance along a polyline</summary>
	/// <remarks>No extrapolation: if the given distance is before or after
	/// the polyline, the queried point will be at its start or end point.
	/// The given distance is either a ratio of the total length, or in the
	/// same units as the polyline's coordinates.</remarks>
	/// <returns>True if the given distance is on the polyline, false if
	/// it is beyond</returns>
	bool QueryPointAlong(PolylineShape polyline, double distance, bool asRatio, out XY point);
}
