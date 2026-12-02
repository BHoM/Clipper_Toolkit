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

        [Description("Transform a polyline to the global XY plane and remove the last point for Clipper2 compatibility.")]
        [Input("pLine", "The polyline to transform and open.")]
        [Input("orientation", "The transformation matrix to apply.")]
        [Input("tolerance", "Distance tolerance used to check whether the polyline is closed.")]
        [Output("polyline", "The transformed polyline with the last point removed for Clipper2.")]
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

        //Geometry oriented to the global XY plane, with its Z coordinate dropped, i.e. projected onto the plane the orientation was computed for.
        public static Point PrepareForClipper(this Point point, TransformMatrix orientation)
        {
            Point pointOnXY = point.Transform(orientation);
            pointOnXY.Z = 0;
            return pointOnXY;
        }

        /***************************************************/

        public static Line PrepareForClipper(this Line line, TransformMatrix orientation)
        {
            return new Line { Start = line.Start.PrepareForClipper(orientation), End = line.End.PrepareForClipper(orientation) };
        }

        /***************************************************/
    }
}
