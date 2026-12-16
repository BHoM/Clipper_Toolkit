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
    public static partial class Compute
    {
        /***************************************************/
        /****              Public methods               ****/
        /***************************************************/

        [Description("Performs a boolean intersection operation between two closed polylines using Clipper2.")]
        [Input("poly1", "The first closed polyline for intersection.")]
        [Input("poly2", "The second closed polyline for intersection.")]
        [Input("plane", "If null, the plane is fitted from the first polyline and the second polyline needs to lie on it. If not null, both polylines are projected onto this plane along its normal before the operation.")]
        [Input("tolerance", "Tolerance for planarity checks and numerical precision. Default is Tolerance.Distance.")]
        [Output("result", "List of closed polylines representing the intersection of the two input polylines. Holes are returned as separate polylines alongside the outer boundaries. Empty if either polyline is open, null if the polylines are invalid or not coplanar.")]
        [PreviousInputNames("plane", "curvePlane")]
        public static List<Polyline> BooleanIntersection(this Polyline poly1, Polyline poly2, Plane plane = null, double tolerance = Tolerance.Distance)
        {
            if (poly1 == null || poly2 == null || poly1.ControlPoints.Count < 3 || poly2.ControlPoints.Count < 3)
                return null;

            if (!poly1.IsClosed(tolerance) || !poly2.IsClosed(tolerance))
            {
                Base.Compute.RecordError("Boolean Intersection works on closed regions.");
                return new List<Polyline>();
            }

            if (plane == null)
            {
                plane = poly1.Plane(tolerance);
                if (plane == null)
                    return null;

                if (poly2.ControlPoints.Any(x => !x.IsInPlane(plane, tolerance)))
                {
                    Base.Compute.RecordError("Clipper BooleanIntersection method only works for coplanar polylines.");
                    return null;
                }
            }

            // Find the orientation matrix to the global XY plane
            TransformMatrix orientation = poly1.OrientationToGlobalXY(plane, tolerance);
            if (orientation == null)
                return null;

            // Transform both polylines to the global XY plane.
            Polyline pLine1OnXY = poly1.PrepareForClipper(orientation, tolerance);
            Polyline pLine2OnXY = poly2.PrepareForClipper(orientation, tolerance);

            // Scale is set to run the intersection at a much larger scale for precision
            double scale = 1 / tolerance;

            Clipper64 clipper = new Clipper64();
            clipper.AddSubject(pLine1OnXY.ToClipPath(scale));
            clipper.AddClip(pLine2OnXY.ToClipPath(scale));

            Paths64 solution = new Paths64();
            clipper.Execute(ClipType.Intersection, FillRule.NonZero, solution);

            // Convert result back to 3D polylines
            List<Polyline> result = solution.ToPolylines(orientation, scale);
            return result;
        }

        /***************************************************/
    }
}



