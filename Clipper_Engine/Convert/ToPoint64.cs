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

using BH.oM.Base.Attributes;
using BH.oM.Geometry;
using Clipper2Lib;
using System;
using System.ComponentModel;

namespace BH.Engine.Clipper
{
    public static partial class Convert
    {
        /***************************************************/
        /****              Public methods               ****/
        /***************************************************/

        [Description("Convert a BHoM Point to a Clipper2 Point64 with scaling for precision. Only the X and Y coordinates are used, Z is ignored.")]
        [Input("point", "The BHoM Point to convert.")]
        [Input("scale", "Scale factor for coordinate precision.")]
        [Output("point64", "The Clipper2 Point64 representation of the input point.")]
        public static Point64 ToPoint64(this Point point, double scale = 1e6)
        {
            return new Point64((long)Math.Round(point.X * scale), (long)Math.Round(point.Y * scale));
        }

        /***************************************************/
    }
}


