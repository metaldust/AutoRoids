using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoRoids.GameBuild.Cache
{
    // Computes aggregate cache counts for diagnostics/telemetry display.
    internal class clsDisplayTotals
    {
        // Sums currently allocated cache entries across key pooled systems.
        internal int DisplayCache()
        {
            int intTotal = 0;
            if (clsCacheGetDebris.lstPolyline != null)
                intTotal += clsCacheGetDebris.lstPolyline.Count;
            if (clsCacheGetVector.lstPolyline != null)
                intTotal += clsCacheGetVector.lstPolyline.Count;
            if (clsCacheGetBullet.lstBullet != null)
                intTotal += clsCacheGetBullet.lstBullet.Count;
            if (clsCacheGetPoint.lstPoint != null)
                intTotal += clsCacheGetPoint.lstPoint.Count;

            return intTotal;
        }   
    }
}
