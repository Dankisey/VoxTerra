using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct FlightSearchBudget
    {
        public int Limit;
        public int Used;
        public bool IsLimited;

        private bool _hasRise;
        private float3 _riseStart;
        private float _riseHeight;
        private float _riseClearance;
        private bool _isRiseClear;
        private float3 _riseEnd;

        public static FlightSearchBudget For(PathQuery query)
        {
            return new FlightSearchBudget { Limit = math.max(1, query.MaxVisitedNodes) };
        }

        public bool TrySpend()
        {
            if (Used >= Limit)
            {
                IsLimited = true;

                return false;
            }

            Used++;

            return true;
        }

        public bool TryReuseRise(float3 start, float height, float clearance, out bool isClear, out float3 end)
        {
            isClear = _isRiseClear;
            end = _riseEnd;

            return _hasRise && math.all(_riseStart == start) && _riseHeight == height && _riseClearance == clearance;
        }

        public void RememberRise(float3 start, float height, float clearance, bool isClear, float3 end)
        {
            _hasRise = true;
            _riseStart = start;
            _riseHeight = height;
            _riseClearance = clearance;
            _isRiseClear = isClear;
            _riseEnd = end;
        }
    }
}
