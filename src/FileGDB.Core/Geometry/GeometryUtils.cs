using System;
using System.Collections.Generic;

namespace FileGDB.Core.Geometry;

/// <summary>
/// Basic geometry operations on double valued coordinates,
/// ignorant of any particular shape representation. 
/// </summary>
public static class GeometryUtils
{
	/// <summary>
	/// Area of the triangle given by the three points, computed using Heron's
	/// formula, see <see href="https://en.wikipedia.org/wiki/Heron%27s_formula"/>.
	/// </summary>
	/// <remarks>Prefer <see cref="SignedArea"/></remarks>
	public static double HeronArea(XY p0, XY p1, XY p2)
	{
		// A = sqrt(s(s-a)(s-b)(s-c)) where a,b,c are side lengths
		// and s = (a+b+c)/2; numerically unstable for small angles.
		// More stable alternative, assuming a >= b >= c:
		// A = 1/4 sqrt((a+(b+c))(c-(a-b))(c+(a-b))(a+(b-c)))

		var a = (p1 - p0).Magnitude;
		var b = (p2 - p1).Magnitude;
		var c = (p0 - p2).Magnitude;

		if (a < b)
		{
			(a, b) = (b, a);
		}

		if (a < c)
		{
			(a, c) = (c, a);
		}

		if (b < c)
		{
			(b, c) = (c, b);
		}

		var t = (a + (b + c)) * (c - (a - b)) * (c + (a - b)) * (a + (b - c));
		var area = 0.25 * Math.Sqrt(t);
		return area;
	}

	/// <summary>
	/// Area of the triangle given by the three points p0, p1, p2;
	/// positive if p0 p1 p2 are ccw, zero if collinear, else negative.
	/// </summary>
	/// <returns>Signed area of the triangle</returns>
	public static double SignedArea(XY p0, XY p1, XY p2)
	{
		var t = (p1.X - p0.X) * (p2.Y - p0.Y) - (p2.X - p0.X) * (p1.Y - p0.Y);
		return t / 2;
	}

	public static double SignedArea2(IReadOnlyList<XY> coords)
	{
		if (coords is null)
			throw new ArgumentNullException(nameof(coords));

		return SignedArea2(coords, 0, coords.Count);

		//int n = coords.Count;
		//for (int i = first; i < n; i++)
		//{
		//	int j = (i + 1) % n;
		//	a += coords[i].X * coords[j].Y;
		//	a -= coords[i].Y * coords[j].X;
		//}
	}

	/// <returns>Twice the signed area of the polygon defined by the given coordinates</returns>
	/// <remarks>Implemented using the "shoelace formula" (see Wikipedia).
	/// Clockwise oriented polygons are considered holes (negative area),
	/// counterclockwise oriented polygons have positive area; the caller
	/// may swap the sign for different conventions</remarks>
	public static double SignedArea2(IReadOnlyList<XY> coords, int start, int count)
	{
		if (coords is null)
			throw new ArgumentNullException(nameof(coords));
		if (start < 0)
			throw new ArgumentOutOfRangeException(nameof(start));
		if (count < 0)
			throw new ArgumentOutOfRangeException(nameof(count));
		if (start + count > coords.Count)
			throw new ArgumentOutOfRangeException();

		double a = 0.0;

		for (int i = 0; i < count; i++)
		{
			int j = (i + 1) % count;
			a += coords[start + i].X * coords[start + j].Y;
			a -= coords[start + i].Y * coords[start + j].X;
		}

		return a;
	}
}
