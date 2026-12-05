using System;
using System.Collections.Generic;
using FileGDB.Core.Geometry;
using Xunit;

namespace FileGDB.Core.Test;

public class GeometryTest
{
	[Fact]
	public void CanEmptyXY()
	{
		Assert.True(XY.Empty.IsEmpty);
		Assert.True(double.IsNaN(XY.Empty.Magnitude));
	}

	[Fact]
	public void CanNormalizedXY()
	{
		var xy = new XY(1, 1); // magnitude is sqrt 2
		Assert.Equal(1.0, xy.Normalized().Magnitude, precision: 9);

		var zero = new XY(0, 0); // magnitude is zero
		Assert.True(zero.Normalized().IsEmpty);
	}

	[Fact]
	public void CanAngleXY()
	{
		Assert.Equal(0.0, new XY(12.34, 0.0).Angle);
		Assert.Equal(Math.PI / 4.0, new XY(1.0, 1.0).Angle);
		Assert.Equal(Math.PI, new XY(-1.0, 0.0).Angle);
		Assert.Equal(-Math.PI / 2.0, new XY(0.0, -1.0).Angle);

		// Special case: zero vector has angle zero (arbitrarily)
		Assert.Equal(0.0, new XY(0.0, 0.0).Angle);

		// Special case: empty vector has angle NaN
		Assert.True(double.IsNaN(XY.Empty.Angle));
	}

	[Fact]
	public void CanSignedAndHeronArea()
	{
		var a = new XY(1, 1);
		var b = new XY(2, 4);
		var c = new XY(5, 3);

		const int precision = 7; // decimal places

		Assert.Equal(5.0, GeometryUtils.HeronArea(a, b, c), precision);
		Assert.Equal(5.0, GeometryUtils.HeronArea(c, b, a), precision);

		Assert.Equal(-5.0, GeometryUtils.SignedArea(a, b, c), precision);
		Assert.Equal(5.0, GeometryUtils.SignedArea(c, b, a), precision);
	}

	[Fact]
	public void CanSignedArea2()
	{
		var a = new XY(1, 1);
		var b = new XY(2, 4);
		var c = new XY(5, 3);

		var p = new XY(6, 6);
		var q = new XY(9, 6);
		var r = new XY(9, 9);
		var s = new XY(6, 9);

		const int precision = 7; // decimal places

		Assert.Equal(-10.0, GeometryUtils.SignedArea2(Coords(a, b, c)), precision);
		Assert.Equal(10.0, GeometryUtils.SignedArea2(Coords(c, b, a)), precision);
		Assert.Equal(18.0, GeometryUtils.SignedArea2(Coords(p, q, r, s)), precision);

		// Duplicated point (closed polygon) is irrelevant:
		Assert.Equal(-10.0, GeometryUtils.SignedArea2(Coords(a, b, c, a)), precision);
		Assert.Equal(10.0, GeometryUtils.SignedArea2(Coords(c, b, a, c)), precision);
		Assert.Equal(18.0, GeometryUtils.SignedArea2(Coords(p, q, r, s, p)), precision);

		// Sublist of points:
		var list = Coords(a, b, c, a, p, q, r, s, p);
		Assert.Equal(-10.0, GeometryUtils.SignedArea2(list, 0, 3));
		Assert.Equal(-10.0, GeometryUtils.SignedArea2(list, 0, 4));
		Assert.Equal(18.0, GeometryUtils.SignedArea2(list, 4, 4));
		Assert.Equal(18.0, GeometryUtils.SignedArea2(list, 4, 5));
	}

	private static IReadOnlyList<XY> Coords(params XY[] points)
	{
		return points;
	}
}
