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
using System.ComponentModel;

namespace BH.Engine.Clipper
{
    public static partial class Modify
    {
        /***************************************************/
        /****              Public methods               ****/
        /***************************************************/

        [Description("Orients a polyline to the global XY plane and projects it onto that plane by dropping its Z coordinates. If the polyline is closed, its last point is removed, because Clipper2 expects implicitly closed paths.")]
        [Input("pLine", "The polyline to prepare for Clipper2.")]
        [Input("orientation", "The transformation matrix that orients the plane of the geometry to the global XY plane.")]
        [Input("tolerance", "Distance tolerance used to check whether the polyline is closed.")]
        [Output("polyline", "The polyline on the global XY plane, without its last point if it is closed.")]
        [PreviousVersion("10.0", "BH.Engine.Clipper.Query.OpenPolylineOnXY(BH.oM.Geometry.Polyline, BH.oM.Geometry.TransformMatrix, System.Double)")]
        public static Polyline PrepareForClipper(this Polyline pLine, TransformMatrix orientation, double tolerance = Tolerance.Distance)
        {
            Polyline pLineOnXY = pLine.Transform(orientation);

            // Exclude the last point because Clipper2 expects the polygon to be implicitly closed (without identical start & end points)
            if (pLineOnXY.IsClosed(tolerance))
                pLineOnXY.ControlPoints.RemoveAt(pLineOnXY.ControlPoints.Count - 1);

            foreach (Point point in pLineOnXY.ControlPoints)
            {
                point.Z = 0;
            }

            return pLineOnXY;
        }

        /***************************************************/

        [Description("Orients a point to the global XY plane and projects it onto that plane by dropping its Z coordinate.")]
        [Input("point", "The point to prepare for Clipper2.")]
        [Input("orientation", "The transformation matrix that orients the plane of the geometry to the global XY plane.")]
        [Output("point", "The point on the global XY plane.")]
        public static Point PrepareForClipper(this Point point, TransformMatrix orientation)
        {
            Point pointOnXY = point.Transform(orientation);
            pointOnXY.Z = 0;
            return pointOnXY;
        }

        /***************************************************/

        [Description("Orients a line to the global XY plane and projects it onto that plane by dropping the Z coordinates of its ends.")]
        [Input("line", "The line to prepare for Clipper2.")]
        [Input("orientation", "The transformation matrix that orients the plane of the geometry to the global XY plane.")]
        [Output("line", "The line on the global XY plane.")]
        public static Line PrepareForClipper(this Line line, TransformMatrix orientation)
        {
            return new Line { Start = line.Start.PrepareForClipper(orientation), End = line.End.PrepareForClipper(orientation) };
        }

        /***************************************************/
    }
}
