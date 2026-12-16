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
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Clipper
{
    public static partial class Query
    {
        /***************************************************/
        /****              Public methods               ****/
        /***************************************************/

        [Description("Fits a plane to a region and checks that all of its control points lie on it. Records an error and returns null if the region is singular (no plane can be fitted) or nonplanar.")]
        [Input("region", "Polyline region to fit the plane to.")]
        [Input("tolerance", "Distance tolerance used to fit the plane and to check that all control points lie on it.")]
        [Output("plane", "Plane of the region, or null if the region is singular or nonplanar.")]
        public static Plane Plane(this Polyline region, double tolerance = Tolerance.Distance)
        {
            if (region?.ControlPoints == null)
                return null;

            Plane plane = region.FitPlane(tolerance);
            if (plane == null)
            {
                Base.Compute.RecordError("The input region is singular, so a plane could not be fitted to it.");
                return null;
            }

            if (region.ControlPoints.Any(x => !x.IsInPlane(plane, tolerance)))
            {
                Base.Compute.RecordError("The input region is nonplanar.");
                return null;
            }

            return plane;
        }

        /***************************************************/
    }
}

