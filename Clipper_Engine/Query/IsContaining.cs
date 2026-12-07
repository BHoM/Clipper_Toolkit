/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *
 *
 * The BHoM is free software: you can redistribute it and/or modify
 * it under the terms of the GNU Lesser General Public License as published by
 * the Free Software Foundation, either version 3.0 of the License, or
 * (at your option) any later version.
 *
 * The BHoM is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 * GNU Lesser General Public License for more details.
 *
 * You should have received a copy of the GNU Lesser General Public License
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.
 */

using BH.Engine.Geometry;
using BH.oM.Base.Attributes;
using BH.oM.Geometry;
using Clipper2Lib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Clipper
{
    public static partial class Query
    {
        /***************************************************/
        /****              Public methods               ****/
        /***************************************************/

        [Description("Checks, for each point, whether it is contained within a closed polyline region, using Clipper2 for efficient point-in-polygon testing.")]
        [Input("region", "The closed polyline region to test against.")]
        [Input("points", "Points to check for containment within the region.")]
        [Input("plane", "If null, the plane is fitted from the region and points that do not lie on it are not contained. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("acceptOnEdge", "Whether to consider points on the boundary of the region as contained.")]
        [Input("tolerance", "Distance tolerance for the planarity checks. Points within this distance of the boundary of the region are considered to lie on it.")]
        [Output("contains", "One value per input point, in input order: true if the point is contained within the region. All values are false if the region is invalid.")]
        [PreviousVersion("10.0", "BH.Engine.Clipper.Compute.IsContaining(BH.oM.Geometry.Polyline, System.Collections.Generic.List<BH.oM.Geometry.Point>, BH.oM.Geometry.Plane, System.Boolean, System.Double)")]
        [PreviousInputNames("plane", "curvePlane")]
        public static IEnumerable<bool> IsContaining(this Polyline region, IEnumerable<Point> points, Plane plane = null, bool acceptOnEdge = true, double tolerance = Tolerance.Distance)
        {
            if (points == null)
            {
                Base.Compute.RecordError("Points are null, so their containment can't be checked.");
                yield break;
            }

            bool checkInPlane = plane == null;
            TransformMatrix orientation = null;
            if (region?.ControlPoints == null || region.ControlPoints.Count < 3 || !region.IsClosed(tolerance))
                Base.Compute.RecordError("The region needs to be a closed polyline with at least 3 control points.");
            else
            {
                if (plane == null)
                    plane = region.Plane(tolerance);

                if (plane != null)
                    orientation = region.OrientationToGlobalXY(plane, tolerance);
            }

            if (orientation == null)
            {
                foreach (Point point in points)
                    yield return false;

                yield break;
            }

            //Clipper2 needs the region without its closing point, while the edges need it closed.
            double scale = 1 / tolerance;
            Polyline openRegionOnXY = region.PrepareForClipper(orientation, tolerance);
            Path64 regionPath = openRegionOnXY.ToClipPath(scale);
            BoundingBox regionBox = openRegionOnXY.Bounds();
            List<Line> edgesOnXY = openRegionOnXY.Close(tolerance).SubParts();

            foreach (Point point in points)
            {
                if (point == null || (checkInPlane && !point.IsInPlane(plane, tolerance)))
                    yield return false;
                else
                    yield return regionPath.IsContainingOnXY(regionBox, edgesOnXY, point.PrepareForClipper(orientation), acceptOnEdge, scale, tolerance);
            }
        }

        /***************************************************/

        [Description("Checks, for each line, whether it is fully contained within a closed polyline region.")]
        [Input("region", "The closed polyline region to test against.")]
        [Input("lines", "Lines to check for containment within the region.")]
        [Input("plane", "If null, the plane is fitted from the region and lines that do not lie on it are not contained. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("acceptOnEdge", "Whether to consider a line touching or running along the boundary of the region as contained.")]
        [Input("tolerance", "Distance tolerance for the planarity checks. Geometry within this distance of the boundary of the region is considered to lie on it.")]
        [Output("contains", "One value per input line, in input order: true if the whole line is contained within the region. All values are false if the region is invalid.")]
        public static IEnumerable<bool> IsContaining(this Polyline region, IEnumerable<Line> lines, Plane plane = null, bool acceptOnEdge = true, double tolerance = Tolerance.Distance)
        {
            if (lines == null)
            {
                Base.Compute.RecordError("Lines are null, so their containment can't be checked.");
                yield break;
            }

            bool checkInPlane = plane == null;
            TransformMatrix orientation = null;
            if (region?.ControlPoints == null || region.ControlPoints.Count < 3 || !region.IsClosed(tolerance))
                Base.Compute.RecordError("The region needs to be a closed polyline with at least 3 control points.");
            else
            {
                if (plane == null)
                    plane = region.Plane(tolerance);

                if (plane != null)
                    orientation = region.OrientationToGlobalXY(plane, tolerance);
            }

            if (orientation == null)
            {
                foreach (Line line in lines)
                    yield return false;

                yield break;
            }

            //Clipper2 needs the region without its closing point, while the edges need it closed.
            double scale = 1 / tolerance;
            Polyline openRegionOnXY = region.PrepareForClipper(orientation, tolerance);
            Path64 regionPath = openRegionOnXY.ToClipPath(scale);
            BoundingBox regionBox = openRegionOnXY.Bounds();
            List<Line> edgesOnXY = openRegionOnXY.Close(tolerance).SubParts();

            foreach (Line line in lines)
            {
                if (line?.Start == null || line.End == null || (checkInPlane && (!line.Start.IsInPlane(plane, tolerance) || !line.End.IsInPlane(plane, tolerance))))
                {
                    yield return false;
                    continue;
                }

                //Ends first, as they are cheap to check and most lines that are not contained fail on them.
                Line lineOnXY = line.PrepareForClipper(orientation);
                yield return regionPath.IsContainingOnXY(regionBox, edgesOnXY, lineOnXY.Start, acceptOnEdge, scale, tolerance)
                    && regionPath.IsContainingOnXY(regionBox, edgesOnXY, lineOnXY.End, acceptOnEdge, scale, tolerance)
                    && regionPath.IsContainingOnXY(regionBox, edgesOnXY, lineOnXY, acceptOnEdge, scale, tolerance);
            }
        }

        /***************************************************/

        [Description("Checks, for each reference polyline, whether it is fully contained within a closed polyline region.")]
        [Input("region", "The closed polyline region to test against.")]
        [Input("refRegions", "Closed polylines to check for containment within the region. Open polylines are not contained.")]
        [Input("plane", "If null, the plane is fitted from the region and reference polylines that do not lie on it are not contained. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("acceptOnEdge", "If false, a reference polyline must lie strictly inside the region: touching the boundary of the region makes it not contained.")]
        [Input("tolerance", "Distance tolerance for the planarity checks. Geometry within this distance of the boundary of the region is considered to lie on it.")]
        [Output("contains", "One value per input reference polyline, in input order: true if it is fully contained within the region. All values are false if the region is invalid.")]
        [PreviousVersion("10.0", "BH.Engine.Clipper.Compute.IsContaining(BH.oM.Geometry.Polyline, System.Collections.Generic.List<BH.oM.Geometry.Polyline>, BH.oM.Geometry.Plane, System.Double)")]
        [PreviousVersion("10.0", "BH.Engine.Clipper.Compute.IsContaining(BH.oM.Geometry.Polyline, BH.oM.Geometry.Polyline, BH.oM.Geometry.Plane, System.Double)")]
        [PreviousInputNames("refRegions", "refRegion")]
        [PreviousInputNames("plane", "curvePlane")]
        public static IEnumerable<bool> IsContaining(this Polyline region, IEnumerable<Polyline> refRegions, Plane plane = null, bool acceptOnEdge = true, double tolerance = Tolerance.Distance)
        {
            if (refRegions == null)
            {
                Base.Compute.RecordError("Reference regions are null, so their containment can't be checked.");
                yield break;
            }

            bool checkInPlane = plane == null;
            TransformMatrix orientation = null;
            if (region?.ControlPoints == null || region.ControlPoints.Count < 3 || !region.IsClosed(tolerance))
                Base.Compute.RecordError("The region needs to be a closed polyline with at least 3 control points.");
            else
            {
                if (plane == null)
                    plane = region.Plane(tolerance);

                if (plane != null)
                    orientation = region.OrientationToGlobalXY(plane, tolerance);
            }

            if (orientation == null)
            {
                foreach (Polyline refRegion in refRegions)
                    yield return false;

                yield break;
            }

            //Clipper2 needs the region without its closing point, while the edges need it closed.
            double scale = 1 / tolerance;
            Polyline openRegionOnXY = region.PrepareForClipper(orientation, tolerance);
            Path64 regionPath = openRegionOnXY.ToClipPath(scale);
            BoundingBox regionBox = openRegionOnXY.Bounds();
            List<Line> edgesOnXY = openRegionOnXY.Close(tolerance).SubParts();

            foreach (Polyline refRegion in refRegions)
            {
                if (refRegion?.ControlPoints == null || refRegion.ControlPoints.Count < 3 || !refRegion.IsClosed(tolerance) || (checkInPlane && refRegion.ControlPoints.Any(x => !x.IsInPlane(plane, tolerance))))
                {
                    yield return false;
                    continue;
                }

                //Vertices first, each checked once, then the edges between them.
                Polyline openRefRegionOnXY = refRegion.PrepareForClipper(orientation, tolerance);
                yield return openRefRegionOnXY.ControlPoints.All(x => regionPath.IsContainingOnXY(regionBox, edgesOnXY, x, acceptOnEdge, scale, tolerance))
                    && openRefRegionOnXY.Close(tolerance).SubParts().All(x => regionPath.IsContainingOnXY(regionBox, edgesOnXY, x, acceptOnEdge, scale, tolerance));
            }
        }


        /***************************************************/
        /****              Private methods              ****/
        /***************************************************/

        [Description("Checks whether a point is contained within a region, all on the global XY plane. Points within tolerance of the boundary are classified with tolerance, because rounding to the Clipper2 integer grid moves points lying on diagonal edges inside or outside. Points further than tolerance from the boundary are classified by Clipper2.")]
        [Input("regionPath", "The region as a scaled Clipper2 path.")]
        [Input("regionBox", "Bounding box of the region on the global XY plane.")]
        [Input("edgesOnXY", "Edges of the region on the global XY plane, including the closing edge.")]
        [Input("pointOnXY", "The point to check, on the global XY plane.")]
        [Input("acceptOnEdge", "Whether to consider a point on the boundary of the region as contained.")]
        [Input("scale", "Scale factor the region path was created with.")]
        [Input("tolerance", "Distance tolerance within which a point is considered to lie on the boundary of the region.")]
        [Output("contains", "True if the point is contained within the region.")]
        private static bool IsContainingOnXY(this Path64 regionPath, BoundingBox regionBox, List<Line> edgesOnXY, Point pointOnXY, bool acceptOnEdge, double scale, double tolerance)
        {
            double x = pointOnXY.X;
            double y = pointOnXY.Y;
            if (x < regionBox.Min.X - tolerance || x > regionBox.Max.X + tolerance || y < regionBox.Min.Y - tolerance || y > regionBox.Max.Y + tolerance)
                return false;

            double squareTolerance = tolerance * tolerance;
            foreach (Line edge in edgesOnXY)
            {
                double sx = edge.Start.X;
                double sy = edge.Start.Y;
                double ex = edge.End.X;
                double ey = edge.End.Y;

                //Point further than tolerance from the bounding box of the edge.
                if ((x < sx - tolerance && x < ex - tolerance) || (x > sx + tolerance && x > ex + tolerance) || (y < sy - tolerance && y < ey - tolerance) || (y > sy + tolerance && y > ey + tolerance))
                    continue;

                double dx = ex - sx;
                double dy = ey - sy;
                double px = x - sx;
                double py = y - sy;
                double squareLength = dx * dx + dy * dy;
                double t = squareLength == 0 ? 0 : Math.Max(0, Math.Min(1, (px * dx + py * dy) / squareLength));
                double qx = px - t * dx;
                double qy = py - t * dy;
                if (qx * qx + qy * qy <= squareTolerance)
                    return acceptOnEdge;
            }

            return Clipper2Lib.Clipper.PointInPolygon(pointOnXY.ToPoint64(scale), regionPath) == PointInPolygonResult.IsInside;
        }

        /***************************************************/

        [Description("Checks whether a line with both of its ends contained within a region stays within the region between them, all on the global XY plane.")]
        [Input("regionPath", "The region as a scaled Clipper2 path.")]
        [Input("regionBox", "Bounding box of the region on the global XY plane.")]
        [Input("edgesOnXY", "Edges of the region on the global XY plane, including the closing edge.")]
        [Input("lineOnXY", "The line to check, on the global XY plane. Both of its ends need to be contained within the region, with the same acceptOnEdge.")]
        [Input("acceptOnEdge", "Whether to consider a line touching or running along the boundary of the region as contained.")]
        [Input("scale", "Scale factor the region path was created with.")]
        [Input("tolerance", "Distance tolerance within which geometry is considered to lie on the boundary of the region.")]
        [Output("contains", "True if the line stays within the region between its ends.")]
        private static bool IsContainingOnXY(this Path64 regionPath, BoundingBox regionBox, List<Line> edgesOnXY, Line lineOnXY, bool acceptOnEdge, double scale, double tolerance)
        {
            //Ends strictly inside and no contact with the boundary between them means the line stays inside.
            if (!acceptOnEdge)
                return lineOnXY.IntersectionParameters(edgesOnXY, tolerance, true).Count == 2;

            //Each piece between consecutive contacts with the boundary is either inside or outside as a whole, so its midpoint decides.
            List<double> parameters = lineOnXY.IntersectionParameters(edgesOnXY, tolerance);
            return lineOnXY.PieceMidPoints(parameters, tolerance).All(x => regionPath.IsContainingOnXY(regionBox, edgesOnXY, x, true, scale, tolerance));
        }

        /***************************************************/

        [Description("Finds the midpoints of the pieces of a line between consecutive split parameters, skipping pieces not longer than the tolerance. The midpoints are yielded lazily, so that the consumer can stop at the first one that decides.")]
        [Input("line", "The line to find the piece midpoints of.")]
        [Input("parameters", "Sorted normalised parameters splitting the line, including 0 and 1 for its ends.")]
        [Input("tolerance", "Pieces not longer than this distance are skipped.")]
        [Output("midPoints", "Midpoints of the pieces of the line longer than the tolerance.")]
        private static IEnumerable<Point> PieceMidPoints(this Line line, List<double> parameters, double tolerance)
        {
            double sx = line.Start.X;
            double sy = line.Start.Y;
            double sz = line.Start.Z;
            double dx = line.End.X - sx;
            double dy = line.End.Y - sy;
            double dz = line.End.Z - sz;
            double minParameterStep = tolerance / Math.Sqrt(dx * dx + dy * dy + dz * dz);

            for (int i = 0; i < parameters.Count - 1; i++)
            {
                if (parameters[i + 1] - parameters[i] <= minParameterStep)
                    continue;

                double t = (parameters[i] + parameters[i + 1]) * 0.5;
                yield return new Point { X = sx + dx * t, Y = sy + dy * t, Z = sz + dz * t };
            }
        }

        /***************************************************/
    }
}
