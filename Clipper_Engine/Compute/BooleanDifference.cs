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

using BH.Engine.Base;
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

        [Description("Performs a boolean difference operation between a main region and a list of reference regions using Clipper2. Open reference regions are ignored, and so are reference regions not lying on the plane fitted from the main region if no plane is provided.")]
        [Input("region", "The main closed polyline region to subtract from.")]
        [Input("refRegions", "List of closed polylines to subtract from the main region.")]
        [Input("plane", "If null, the plane is fitted from the main region and reference regions that do not lie on it are ignored. If not null, all geometry is projected onto this plane along its normal before the operation.")]
        [Input("tolerance", "Tolerance for planarity checks and numerical precision. Default is Tolerance.Distance.")]
        [Output("result", "List of closed polylines representing the difference (main region minus reference regions). Holes are returned as separate polylines alongside the outer boundaries. A copy of the main region if there is nothing to subtract, null if the main region or the list of reference regions is invalid.")]
        [PreviousInputNames("plane", "curvePlane")]
        public static List<Polyline> BooleanDifference(this Polyline region, List<Polyline> refRegions, Plane plane = null, double tolerance = Tolerance.Distance)
        {
            if (region?.ControlPoints == null || region.ControlPoints.Count < 3 || region.ControlPoints.Any(x => x == null) || refRegions == null)
                return null;

            if (!region.IsClosed(tolerance))
            {
                Base.Compute.RecordError("Boolean Difference works on closed regions.");
                return null;
            }

            List<Polyline> nonNull = refRegions.Where(x => x?.ControlPoints != null && x.ControlPoints.Count >= 3 && x.ControlPoints.All(y => y != null)).ToList();
            List<Polyline> clipRegions = nonNull.Where(x => x.IsClosed(tolerance)).ToList();
            if (clipRegions.Count < nonNull.Count)
                Base.Compute.RecordWarning("Boolean Difference works on closed regions: open reference regions were ignored.");

            if (clipRegions.Count == 0)
                return new List<Polyline> { region.DeepClone() };

            if (plane == null)
            {
                plane = region.Plane(tolerance);
                if (plane == null)
                    return null;

                // An opening on another plane must not discard the subject. Subtract only the clips that lie on this plane.
                clipRegions = clipRegions.Where(x => x.ControlPoints.All(y => y.IsInPlane(plane, tolerance))).ToList();
                if (clipRegions.Count == 0)
                    return new List<Polyline> { region.DeepClone() };
            }

            // Find the orientation matrix to the global XY plane
            TransformMatrix orientation = region.OrientationToGlobalXY(plane, tolerance);
            if (orientation == null)
                return null;

            // Transform main region to the global XY plane
            Polyline regionOnXY = region.PrepareForClipper(orientation, tolerance);

            // Scale is set to run the difference at a much larger scale for precision
            double scale = 1 / tolerance;

            // Convert reference regions to Paths64
            Paths64 clipPaths = new Paths64();
            foreach (Polyline refRegion in clipRegions)
            {
                Polyline refRegionOnXY = refRegion.PrepareForClipper(orientation, tolerance);
                clipPaths.Add(refRegionOnXY.ToClipPath(scale));
            }

            // Perform difference operation
            Clipper64 clipper = new Clipper64();
            clipper.AddSubject(regionOnXY.ToClipPath(scale));
            clipper.AddClip(clipPaths);

            Paths64 solution = new Paths64();
            clipper.Execute(ClipType.Difference, FillRule.NonZero, solution);

            // Convert result back to 3D polylines
            List<Polyline> result = solution.ToPolylines(orientation, scale);
            return result;
        }

        /***************************************************/
    }
}


