namespace ACS_Yoda_Tweaks
{
	public class Throttle
	{
		public Throttle(float intervalS)
		{
			IntervalInS = intervalS;
		}

		private float Total;
		public float IntervalInS;

		public bool Check(float dt)
		{
			Total += dt;
			if (Total >= IntervalInS)
			{
				Total = 0;
				return true;
			}
			return false;
		}

		public bool Check(ref float dt)
		{
			Total += dt;
			dt = Total;
			if (Total >= IntervalInS)
			{
				Total = 0;
				return true;
			}
			return false;
		}
	}
}