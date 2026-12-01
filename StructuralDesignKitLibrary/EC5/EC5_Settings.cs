using System.Threading;

namespace StructuralDesignKitLibrary.EC5
{
	public static class EC5_Settings
	{
		/// <summary>
		/// Build-level / global default National Annex for the library.
		/// Change this default (or define compiler symbol DIN_NA) to build the entire library for UK_BS vs Germany_DIN.
		/// </summary>
#if DIN_NA
		public static EC5_Utilities.NationalAnnex DefaultNationalAnnex { get; set; } = EC5_Utilities.NationalAnnex.Germany_DIN;
#else
		public static EC5_Utilities.NationalAnnex DefaultNationalAnnex { get; set; } = EC5_Utilities.NationalAnnex.UK_BS;
#endif

		/// <summary>
		/// Global option controlling whether extended DIN-style interaction checks
		/// (quadratic biaxial shear Eq. NA.54, combined torsion+shear Eq. NA.55, and biaxial LTB Eq. NA.60/61)
		/// are also evaluated when ActiveNationalAnnex is UK_BS or Standard.
		/// Note: When ActiveNationalAnnex is Germany_DIN, these checks are always active.
		/// </summary>
		public static bool UseExtendedInteractionChecks { get; set; } = false;

		private static ThreadLocal<EC5_Utilities.NationalAnnex?> _threadOverride =
			new ThreadLocal<EC5_Utilities.NationalAnnex?>(() => null);

		private static ThreadLocal<bool?> _extendedInteractionsOverride =
			new ThreadLocal<bool?>(() => null);

		/// <summary>
		/// Active National Annex (uses per-thread override if set, otherwise falls back to DefaultNationalAnnex).
		/// </summary>
		public static EC5_Utilities.NationalAnnex ActiveNationalAnnex
		{
			get => _threadOverride.Value ?? DefaultNationalAnnex;
			set => _threadOverride.Value = value;
		}

		/// <summary>
		/// Resolves whether extended interaction checks apply, accounting for Germany_DIN, per-call overrides, and settings.
		/// </summary>
		public static bool ResolveExtendedInteractionChecks(bool? perCallOverride = null)
		{
			if (ActiveNationalAnnex == EC5_Utilities.NationalAnnex.Germany_DIN) return true;
			if (perCallOverride.HasValue) return perCallOverride.Value;
			return _extendedInteractionsOverride.Value ?? UseExtendedInteractionChecks;
		}

		/// <summary>
		/// Optional per-thread override for UseExtendedInteractionChecks (useful in parallel unit tests).
		/// </summary>
		public static bool? ThreadExtendedInteractionChecksOverride
		{
			get => _extendedInteractionsOverride.Value;
			set => _extendedInteractionsOverride.Value = value;
		}

		/// <summary>
		/// Clears any per-thread overrides so the thread falls back to DefaultNationalAnnex and UseExtendedInteractionChecks.
		/// </summary>
		public static void ClearThreadOverrides()
		{
			_threadOverride.Value = null;
			_extendedInteractionsOverride.Value = null;
		}
	}
}
