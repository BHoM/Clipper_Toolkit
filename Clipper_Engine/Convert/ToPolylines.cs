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
    public static partial class Convert
    {
        /***************************************************/
        /****              Public methods               ****/
        /***************************************************/

        [Description("Converts Clipper2 Paths64 back to closed BHoM Polylines: unscales them and maps them from the global XY plane back to the plane of the original geometry with the inverse of the orientation.")]
        [Input("solution", "The Clipper2 Paths64 solution to convert.")]
        [Input("orientation", "The transformation matrix that oriented the original geometry to the global XY plane before it was converted to Clipper2 paths.")]
        [Input("scale", "Scale factor the geometry was multiplied by when converted to Clipper2 paths. Default is 1e6.")]
        [Output("polylines", "List of closed BHoM Polylines transformed back to the original coordinate system.")]
        public static List<Polyline> ToPolylines(this Paths64 solution, TransformMatrix orientation, double scale = 1e6)
        {
            if (solution.Count == 0)
                return new List<Polyline>();

            List<Polyline> result = new List<Polyline>();
            double[,] m = orientation.Invert().Matrix;

            foreach (Path64 path in solution)
            {
                if (path.Count == 0)
                    continue;

                //Unscaled and transformed back in one pass. Points on XY have Z = 0, so the third column of the matrix does not contribute.
                List<Point> points = new List<Point>(path.Count + 1);
                foreach (Point64 point in path)
                {
                    double x = point.X / scale;
                    double y = point.Y / scale;
                    points.Add(new Point { X = m[0, 0] * x + m[0, 1] * y + m[0, 3], Y = m[1, 0] * x + m[1, 1] * y + m[1, 3], Z = m[2, 0] * x + m[2, 1] * y + m[2, 3] });
                }

                //Clipper2 paths are implicitly closed, so the first point needs repeating at the end, unless a degenerate path already ends within one grid unit of it.
                //Squared in double, as squaring a long overflows for edges longer than about 3e9 grid units.
                double dx = path[0].X - path[path.Count - 1].X;
                double dy = path[0].Y - path[path.Count - 1].Y;
                if (dx * dx + dy * dy > 1)
                    points.Add(new Point { X = points[0].X, Y = points[0].Y, Z = points[0].Z });
                result.Add(new Polyline { ControlPoints = points });
            }

            return result;
        }

        /***************************************************/
    }
}


