using System;

namespace SporeSlop.Genetics
{
    // One session of control. Idle time is local to this connection, age belongs to the body.
    public sealed class LifeClock
    {
        double _idle;
        public bool Paused { get; private set; }

        public void Activity()
        {
            _idle = 0;
            Paused = false;
        }

        public void Tick(CreatureRecord body, double seconds, double idleLimit, bool moving)
        {
            if (!double.IsFinite(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (moving || idleLimit <= 0)
                Activity();
            else
            {
                double active = Math.Max(0, idleLimit - _idle);
                _idle += seconds;
                Paused = _idle >= idleLimit;
                seconds = Math.Min(seconds, active);
            }
            body.ConfirmAge(Math.Min(body.AgeSeconds + seconds, body.LifespanSeconds));
        }
    }
}
