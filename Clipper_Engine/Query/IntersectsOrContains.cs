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

        [Description("Checks, for each line, whether it intersects a closed polyline region or is contained within it, i.e. whether any part of the line overlaps the region.")]
        [Input("region", "The closed polyline region to test against.")]
        [Input("lines", "Lines to check against the region.")]
        [Input("plane", "If null, the plane is fitted from the region and lines that do not lie on it do not overlap it. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("acceptOnEdge", "Whether a line that only touches or runs along the boundary of the region counts. If false, some part of the line needs to lie strictly inside the region.")]
        [Input("tolerance", "Distance tolerance for the planarity checks. Geometry within this distance of the boundary of the region is considered to lie on it.")]
        [Output("intersectsOrContains", "One value per input line, in input order: true if the line intersects or is contained within the region. All values are false if the region is invalid.")]
        public static IEnumerable<bool> IntersectsOrContains(this Polyline region, IEnumerable<Line> lines, Plane plane = null, bool acceptOnEdge = true, double tolerance = Tolerance.Distance)
        {
            if (lines == null)
            {
                Base.Compute.RecordError("Lines are null, so their overlap with the region can't be checked.");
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
                    yield return false;
                else
                    yield return regionPath.IntersectsOrContainsOnXY(regionBox, edgesOnXY, line.PrepareForClipper(orientation), acceptOnEdge, scale, tolerance);
            }
        }

        /***************************************************/

        [Description("Checks, for each reference polyline, whether it overlaps a closed polyline region: crosses it, is contained within it or contains it.")]
        [Input("region", "The closed polyline region to test against.")]
        [Input("refRegions", "Closed polylines to check against the region. Open polylines do not overlap it.")]
        [Input("plane", "If null, the plane is fitted from the region and reference polylines that do not lie on it do not overlap it. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("acceptOnEdge", "Whether a reference polyline that only touches the boundary of the region counts. If false, the interiors of the two regions need to overlap.")]
        [Input("tolerance", "Distance tolerance for the planarity checks. Geometry within this distance of the boundary of the region is considered to lie on it. If acceptOnEdge is false, overlaps narrower than twice the tolerance are ignored.")]
        [Output("intersectsOrContains", "One value per input reference polyline, in input order: true if it overlaps the region. All values are false if the region is invalid.")]
        public static IEnumerable<bool> IntersectsOrContains(this Polyline region, IEnumerable<Polyline> refRegions, Plane plane = null, bool acceptOnEdge = true, double tolerance = Tolerance.Distance)
        {
            if (refRegions == null)
            {
                Base.Compute.RecordError("Reference regions are null, so their overlap with the region can't be checked.");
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

            //Clipper2 needs the regions without their closing points, while the edges need them closed.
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

                Polyline openRefRegionOnXY = refRegion.PrepareForClipper(orientation, tolerance);
                BoundingBox refRegionBox = openRefRegionOnXY.Bounds();
                if (!regionBox.IsInRange(refRegionBox, tolerance))
                {
                    yield return false;
                    continue;
                }

                if (acceptOnEdge)
                {
                    //The closed regions meet if a vertex of the reference region lies inside or on the region, if their boundaries meet or if the region lies inside the reference region.
                    List<Line> refEdgesOnXY = openRefRegionOnXY.Close(tolerance).SubParts();
                    yield return openRefRegionOnXY.ControlPoints.Any(x => regionPath.IsContainingOnXY(regionBox, edgesOnXY, x, true, scale, tolerance))
                        || refEdgesOnXY.Any(x => x.IntersectionParameters(edgesOnXY, tolerance, true).Count > 2)
                        || openRefRegionOnXY.ToClipPath(scale).IsContainingOnXY(refRegionBox, refEdgesOnXY, openRegionOnXY.ControlPoints[0], true, scale, tolerance);

                    continue;
                }

                //The area of the overlap decides - covers crossing, containment either way and identical regions.
                //A vertex strictly inside the region is not enough on its own, as it can be the tip of a zero-width spike of a degenerate reference region.
                Clipper64 clipper = new Clipper64();
                clipper.AddSubject(regionPath);
                clipper.AddClip(openRefRegionOnXY.ToClipPath(scale));
                Paths64 overlap = new Paths64();
                clipper.Execute(ClipType.Intersection, FillRule.NonZero, overlap);

                if (overlap.Count == 0)
                {
                    yield return false;
                    continue;
                }

                //The overlap is shrunk by the tolerance (1 grid unit), so slivers narrower than twice the tolerance do not count.
                //Those come from regions touching within tolerance and from rounding to the Clipper2 integer grid along shared edges.
                Paths64 overlapCore = Clipper2Lib.Clipper.InflatePaths(overlap, -1, JoinType.Miter, EndType.Polygon);
                yield return Math.Abs(Clipper2Lib.Clipper.Area(overlapCore)) > 0;
            }
        }


        /***************************************************/
        /****              Private methods              ****/
        /***************************************************/

        [Description("Checks whether a line intersects a region or is contained within it, all on the global XY plane.")]
        [Input("regionPath", "The region as a scaled Clipper2 path.")]
        [Input("regionBox", "Bounding box of the region on the global XY plane.")]
        [Input("edgesOnXY", "Edges of the region on the global XY plane, including the closing edge.")]
        [Input("lineOnXY", "The line to check, on the global XY plane.")]
        [Input("acceptOnEdge", "Whether a line that only touches or runs along the boundary of the region counts. If false, some part of the line needs to lie strictly inside the region.")]
        [Input("scale", "Scale factor the region path was created with.")]
        [Input("tolerance", "Distance tolerance within which geometry is considered to lie on the boundary of the region.")]
        [Output("intersectsOrContains", "True if the line intersects or is contained within the region.")]
        private static bool IntersectsOrContainsOnXY(this Path64 regionPath, BoundingBox regionBox, List<Line> edgesOnXY, Line lineOnXY, bool acceptOnEdge, double scale, double tolerance)
        {
            Point start = lineOnXY.Start;
            Point end = lineOnXY.End;

            //Line further than tolerance from the bounding box of the region.
            if (Math.Max(start.X, end.X) < regionBox.Min.X - tolerance || Math.Min(start.X, end.X) > regionBox.Max.X + tolerance || Math.Max(start.Y, end.Y) < regionBox.Min.Y - tolerance || Math.Min(start.Y, end.Y) > regionBox.Max.Y + tolerance)
                return false;

            //An end inside the region (or on its boundary, if accepted) is enough, and it is cheap to check.
            if (regionPath.IsContainingOnXY(regionBox, edgesOnXY, start, acceptOnEdge, scale, tolerance) || regionPath.IsContainingOnXY(regionBox, edgesOnXY, end, acceptOnEdge, scale, tolerance))
                return true;

            //Both ends are outside, so any contact with the boundary between them counts.
            if (acceptOnEdge)
                return lineOnXY.IntersectionParameters(edgesOnXY, tolerance, true).Count > 2;

            //Each piece between consecutive contacts with the boundary is either inside or outside as a whole, so its midpoint decides.
            List<double> parameters = lineOnXY.IntersectionParameters(edgesOnXY, tolerance);
            return lineOnXY.PieceMidPoints(parameters, tolerance).Any(x => regionPath.IsContainingOnXY(regionBox, edgesOnXY, x, false, scale, tolerance));
        }

        /***************************************************/
    }
}
