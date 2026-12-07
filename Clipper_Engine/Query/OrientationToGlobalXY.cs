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
using BH.oM.Geometry.CoordinateSystem;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Clipper
{
    public static partial class Query
    {
        /***************************************************/
        /****               Public Methods              ****/
        /***************************************************/

        [Description("Finds a transform matrix that orients a plane to the global XY plane: the origin of the plane is mapped to the global origin and its normal to the global Z axis. The in-plane X axis points from the first control point of the polyline towards the first other control point that does not project onto the same point of the plane. Geometry lying off the plane is mapped to a non-zero Z, so dropping its Z coordinate projects it onto the plane along its normal.")]
        [Input("planarCurve", "A BHoM Polyline used to pick the in-plane X axis of the orientation. It does not need to lie on the plane.")]
        [Input("plane", "A BHoM Plane to orient to the global XY plane.")]
        [Input("tolerance", "Distance tolerance used to decide whether two control points project onto the same point of the plane.")]
        [Output("orientationMatrix", "A BHoM TransformMatrix that orients the plane to the global XY plane. Null if the polyline or the plane is invalid, or if all control points project onto the same point of the plane.")]
        [PreviousVersion("10.0", "BH.Engine.Geometry.Clipper.Modify.OrientationToGlobalXY(BH.oM.Geometry.Polyline, BH.oM.Geometry.Plane, System.Double)")]
        public static TransformMatrix OrientationToGlobalXY(this Polyline planarCurve, Plane plane, double tolerance)
        {
            if (planarCurve?.ControlPoints == null || planarCurve.ControlPoints.Count < 2)
            {
                Base.Compute.RecordError("Polyline is null or has fewer than two control points, so it can't be oriented to the global XY plane.");
                return null;
            }

            if (plane?.Origin == null || plane.Normal == null)
            {
                Base.Compute.RecordError("Plane is null or has a null origin or normal, so it can't be oriented to the global XY plane.");
                return null;
            }

            double sqTol = tolerance * tolerance;
            if (plane.Normal.SquareLength() == 0)
            {
                Base.Compute.RecordError("Plane normal has zero length, so the plane can't be oriented to the global XY plane.");
                return null;
            }

            Vector normal = plane.Normal.Normalise();

            Vector x = null;
            Point first = planarCurve.ControlPoints[0];
            foreach (Point second in planarCurve.ControlPoints.Skip(1))
            {
                Vector segment = second - first;
                Vector inPlane = segment - normal * segment.DotProduct(normal);
                if (inPlane.SquareLength() > sqTol)
                {
                    x = inPlane.Normalise();
                    break;
                }
            }

            if (x == null)
            {
                Base.Compute.RecordError("Polyline is degenerate (all points project onto a single point of the plane).");
                return null;
            }

            Vector y = normal.CrossProduct(x);
            Cartesian cs = new Cartesian(plane.Origin, x, y, normal);
            return cs.OrientationMatrix(new Cartesian());
        }

        /***************************************************/
    }
}

