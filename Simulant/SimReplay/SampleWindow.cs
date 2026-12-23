namespace Simulant.SimReplay
{
    // 靜止時只留心跳；開始移動前補上最後一個靜止樣本，避免插值讓角色提前起步。
    internal sealed class SampleWindow
    {
        private ActorSample[] _last;
        private double _written, _observed;
        internal ActorSample[] Previous { get; private set; }

        internal bool Update(double time, ActorSample[] current, out double? held)
        {
            held = null;
            var same = _last != null && _last.Length == current.Length;
            for (var i = 0; same && i < current.Length; i++)
            {
                var a = _last[i];
                var b = current[i];
                same = a.X == b.X && a.Y == b.Y && a.Z == b.Z && a.Heading == b.Heading &&
                    a.Hp == b.Hp && a.MaxHp == b.MaxHp && a.Flag == b.Flag;
            }
            if (same && time - _written < 1)
            {
                _observed = time;
                return false;
            }
            if (!same && _last != null && _observed > _written && _observed < time)
                held = _observed;
            Previous = _last;
            _last = current;
            _written = _observed = time;
            return true;
        }
    }
}
