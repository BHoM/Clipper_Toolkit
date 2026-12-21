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
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace BH.Engine.Clipper
{
    public static partial class Query
    {
        /***************************************************/
        /****              Private methods              ****/
        /***************************************************/

        [Description("Finds the parameters along a line at which it meets a set of reference lines. Computed in the XY plane, Z coordinates are ignored. A reference line meets the line where it crosses it or where one of its ends lies within tolerance of it, so reference lines running along the line split it at their ends.")]
        [Input("lineOnXY", "The line to find the parameters along.")]
        [Input("refLines", "The reference lines to intersect the line with.")]
        [Input("tolerance", "Distance tolerance within which an end of a reference line counts as lying on the line.")]
        [Input("stopAtFirst", "If true, the search stops at the first parameter found between the ends of the line, and the parameters are not sorted.")]
        [Output("parameters", "Normalised parameters along the line, always including 0 and 1 for its ends. A parameter is repeated where several reference lines meet the line at the same point. Sorted unless stopAtFirst is true.")]
        private static List<double> IntersectionParameters(this Line lineOnXY, List<Line> refLines, double tolerance, bool stopAtFirst = false)
        {
            List<double> parameters = new List<double> { 0, 1 };

            double ax = lineOnXY.Start.X;
            double ay = lineOnXY.Start.Y;
            double dx = lineOnXY.End.X - ax;
            double dy = lineOnXY.End.Y - ay;
            double squareLength = dx * dx + dy * dy;
            if (squareLength == 0)
                return parameters;

            //Signed distances from the line below are scaled by its length, and so is the tolerance they are compared against.
            double scaledTolerance = tolerance * Math.Sqrt(squareLength);

            void AddIfBetweenEnds(double t)
            {
                if (t > 0 && t < 1)
                    parameters.Add(t);
            }

            foreach (Line refLine in refLines)
            {
                //Ends of the reference line relative to the start of the line.
                double sx = refLine.Start.X - ax;
                double sy = refLine.Start.Y - ay;
                double ex = refLine.End.X - ax;
                double ey = refLine.End.Y - ay;

                double startDistance = dx * sy - dy * sx;
                double endDistance = dx * ey - dy * ex;

                //Both ends further than tolerance on the same side of the line.
                if ((startDistance > scaledTolerance && endDistance > scaledTolerance) || (startDistance < -scaledTolerance && endDistance < -scaledTolerance))
                    continue;

                bool startOnLine = Math.Abs(startDistance) <= scaledTolerance;
                bool endOnLine = Math.Abs(endDistance) <= scaledTolerance;

                if (startOnLine)
                    AddIfBetweenEnds((dx * sx + dy * sy) / squareLength);

                if (endOnLine)
                    AddIfBetweenEnds((dx * ex + dy * ey) / squareLength);

                //Ends further than tolerance on opposite sides of the line, so the reference line crosses it.
                if (!startOnLine && !endOnLine)
                {
                    double u = startDistance / (startDistance - endDistance);
                    double px = sx + u * (ex - sx);
                    double py = sy + u * (ey - sy);
                    AddIfBetweenEnds((dx * px + dy * py) / squareLength);
                }

                if (stopAtFirst && parameters.Count > 2)
                    return parameters;
            }

            if (!stopAtFirst)
                parameters.Sort();

            return parameters;
        }

        /***************************************************/
    }
}

