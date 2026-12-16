/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2027, the respective contributors. All rights reserved.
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

        [Description("Checks, for each point, whether it is inside the outer boundary of a planar surface but not inside one of its holes. A point on the outer boundary or on the boundary of a hole counts as being on the face.")]
        [Input("points", "Points that are potentially on the planar surface.")]
        [Input("surface", "A planar surface with polyline boundaries that can have inner boundaries/holes.")]
        [Input("plane", "If null, the points need to lie in the plane of the surface and within its boundaries. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("tolerance", "Distance tolerance for the planarity and containment checks. Points within this distance of a boundary are considered to lie on it.")]
        [Output("isOnFace", "One value per input point, in input order: true if the point is inside the outer boundary and not inside a hole. All values are false if the surface is invalid.")]
        public static IEnumerable<bool> IsOnFace(this IEnumerable<Point> points, PlanarSurface surface, Plane plane = null, double tolerance = Tolerance.Distance)
        {
            if (points == null)
            {
                Base.Compute.RecordError("Points are null, so it can't be checked whether they are on the face.");
                yield break;
            }

            Polyline outer = surface?.ExternalBoundary as Polyline;
            List<Polyline> inner = surface?.InternalBoundaries?.Select(x => x as Polyline).ToList() ?? new List<Polyline>();
            if (outer == null || inner.Any(x => x == null))
            {
                Base.Compute.RecordError("Clipper IsOnFace method only works for planar surfaces with polyline boundaries.");
                foreach (Point point in points)
                    yield return false;

                yield break;
            }

            foreach (bool isOnFace in points.IsOnFace(outer, inner, plane, tolerance))
                yield return isOnFace;
        }

        /***************************************************/

        [Description("Checks, for each point, whether it is inside an outer region but not inside one of the inner regions (holes). A point on the outer boundary or on the boundary of a hole counts as being on the face.")]
        [Input("points", "Points that are potentially on the face.")]
        [Input("outer", "Closed polyline defining the outer boundary of the face.")]
        [Input("inner", "Closed polylines defining the holes of the face.")]
        [Input("plane", "If null, the points and the holes need to lie in the plane of the outer region, and the points within its boundaries. If not null, all geometry is projected onto this plane along its normal before the check.")]
        [Input("tolerance", "Distance tolerance for the planarity and containment checks. Points within this distance of a boundary are considered to lie on it.")]
        [Output("isOnFace", "One value per input point, in input order: true if the point is inside the outer region and not inside a hole. All values are false if the outer region or any of the holes is invalid.")]
        public static IEnumerable<bool> IsOnFace(this IEnumerable<Point> points, Polyline outer, List<Polyline> inner, Plane plane = null, double tolerance = Tolerance.Distance)
        {
            if (points == null)
            {
                Base.Compute.RecordError("Points are null, so it can't be checked whether they are on the face.");
                yield break;
            }

            inner = inner?.Where(x => x != null).ToList() ?? new List<Polyline>();

            bool checkInPlane = plane == null;
            TransformMatrix orientation = null;
            if (outer?.ControlPoints == null || outer.ControlPoints.Count < 3 || !outer.IsClosed(tolerance)
                || inner.Any(x => x.ControlPoints == null || x.ControlPoints.Count < 3 || !x.IsClosed(tolerance)))
                Base.Compute.RecordError("The outer region and all holes of the face need to be closed polylines with at least 3 control points.");
            else
            {
                if (plane == null)
                {
                    plane = outer.Plane(tolerance);

                    //The holes are checked against the plane of the outer region rather than their own, so they need to lie on it.
                    if (plane != null && inner.Any(x => x.ControlPoints.Any(y => !y.IsInPlane(plane, tolerance))))
                    {
                        Base.Compute.RecordError("Clipper IsOnFace method only works for holes coplanar with the outer region.");
                        plane = null;
                    }
                }

                if (plane != null)
                    orientation = outer.OrientationToGlobalXY(plane, tolerance);
            }

            if (orientation == null)
            {
                foreach (Point point in points)
                    yield return false;

                yield break;
            }

            //Clipper2 needs the regions without their closing points, while the edges need them closed.
            double scale = 1 / tolerance;
            Polyline openOuterOnXY = outer.PrepareForClipper(orientation, tolerance);
            Path64 outerPath = openOuterOnXY.ToClipPath(scale);
            BoundingBox outerBox = openOuterOnXY.Bounds();
            List<Line> outerEdgesOnXY = openOuterOnXY.Close(tolerance).SubParts();

            List<Polyline> openInnerOnXY = inner.Select(x => x.PrepareForClipper(orientation, tolerance)).ToList();
            List<Path64> innerPaths = openInnerOnXY.Select(x => x.ToClipPath(scale)).ToList();
            List<BoundingBox> innerBoxes = openInnerOnXY.Select(x => x.Bounds()).ToList();
            List<List<Line>> innerEdgesOnXY = openInnerOnXY.Select(x => x.Close(tolerance).SubParts()).ToList();

            foreach (Point point in points)
            {
                if (point == null || (checkInPlane && !point.IsInPlane(plane, tolerance)))
                {
                    yield return false;
                    continue;
                }

                Point pointOnXY = point.PrepareForClipper(orientation);
                if (!outerPath.IsContainingOnXY(outerBox, outerEdgesOnXY, pointOnXY, true, scale, tolerance))
                {
                    yield return false;
                    continue;
                }

                bool isInHole = false;
                for (int i = 0; i < innerPaths.Count && !isInHole; i++)
                {
                    isInHole = innerPaths[i].IsContainingOnXY(innerBoxes[i], innerEdgesOnXY[i], pointOnXY, false, scale, tolerance);
                }

                yield return !isInHole;
            }
        }

        /***************************************************/
    }
}

