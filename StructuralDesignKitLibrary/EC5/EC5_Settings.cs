using System.Threading;

namespace StructuralDesignKitLibrary.EC5
{
	public static class EC5_Settings
	{
		private static ThreadLocal<EC5_Utilities.NationalAnnex> _activeAnnex = new ThreadLocal<EC5_Utilities.NationalAnnex>(() => EC5_Utilities.NationalAnnex.Standard);

		public static EC5_Utilities.NationalAnnex ActiveNationalAnnex
		{
			get => _activeAnnex.Value;
			set => _activeAnnex.Value = value;
		}
	}
}
