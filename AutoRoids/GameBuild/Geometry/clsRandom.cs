using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoRoids.GameBuild.Geometry
{
    internal class clsRandom
    {
        internal double Randomize(Random random, double dblValue, double dblRandom)
        {
            dblValue += dblRandom;

            return dblValue;
        }

        internal double RandomizeNegative(Random random, double dblValue)
        {
            if (GetRandomBoolean(random))
                dblValue *= -1;

            return dblValue;
        }

        internal double GetRandom(Random random, double minValue, double maxValue, double increment)
        {
            double randomValue = minValue;

            if (maxValue > minValue)
            {
                // Calculate the number of possible values within the range and increment
                int numberOfPossibleValues = (int)((maxValue - minValue) / increment) + 1;

                // Generate a random index within the range of possible values
                int randomIndex = random.Next(0, numberOfPossibleValues);

                // Calculate the random double value based on the random index and increment
                randomValue = minValue + randomIndex * increment;
            }
            return randomValue;
        }

        private static bool GetRandomBoolean(Random random)
        {
            return random.Next(2) == 0;
        }
    }
}
