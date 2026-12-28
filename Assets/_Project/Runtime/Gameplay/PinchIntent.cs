namespace Titan
{
    public enum PinchUse { None, Grab, Free }

    // Decide once on the closing edge. A rejected or interrupted grab stays
    // reserved until release so it cannot produce an orb or a second grab.
    public struct PinchIntent
    {
        public PinchUse Use { get; private set; }

        public void Step(HandFrame hand, bool nearObject)
        {
            if (!hand.valid || !hand.pinching) Use = PinchUse.None;
            else if (Use == PinchUse.None) Use = nearObject ? PinchUse.Grab : PinchUse.Free;
        }
    }
}
