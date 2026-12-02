using System;
using System.Collections.Generic;
using Xunit;
using StructuralDesignKitLibrary.CrossSections;
using StructuralDesignKitLibrary.EC5;
using StructuralDesignKitLibrary.Materials;
using StructuralDesignKitLibrary.Connections.Fasteners;
using StructuralDesignKitLibrary.Connections.SteelTimberShear;
using StructuralDesignKitLibrary.Connections.TimberTimberShear;
using static StructuralDesignKitLibrary.EC5.EC5_Utilities;

namespace StructuraldesignKitTesting
{
    public class EC5NationalAnnexTests
    {
        [Fact]
        public void DefaultAnnex_IsUKBS_And_Ym_And_Kcr_MatchNationalAnnexes()
        {
            try
            {
                EC5_Settings.ClearThreadOverrides();
                Assert.Equal(NationalAnnex.UK_BS, EC5_Settings.ActiveNationalAnnex);

                var c24 = new MaterialTimberSoftwood("C24");
                var gl24 = new MaterialTimberGlulam("GL24h");

                // UKNA Table NA.3 (inc. A2:2012) & Kcr
                Assert.Equal(1.3, EC5_Factors.Ym(TimberType.Softwood, isPackageMarked: false));
                Assert.Equal(2.0, EC5_Factors.Ym(TimberType.Softwood, isPackageMarked: true));
                Assert.Equal(2.0, EC5_Factors.Ym(TimberType.Hardwood, isPackageMarked: true));
                Assert.Equal(1.25, EC5_Factors.Ym(TimberType.Glulam));
                Assert.Equal(1.25, EC5_Factors.Ym(TimberType.Baubuche));
                Assert.Equal(1.2, EC5_Factors.Ym(TimberType.LVL));
                Assert.Equal(1.2, EC5_Factors.Ym(TimberType.OSB));
                Assert.Equal(0.67, EC5_Factors.Kcr(c24), 4);
                Assert.Equal(0.67, EC5_Factors.Kcr(gl24), 4);

                // Standard EC5 does not apply 2.0 to package-marked timber
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.Standard;
                Assert.Equal(1.3, EC5_Factors.Ym(TimberType.Softwood, isPackageMarked: true));
                Assert.Equal(1.25, EC5_Factors.Ym(TimberType.Baubuche));

                // German DIN NA uses 1.3 across all timber types and 2.0/fvk or 2.5/fvk for Kcr
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.Germany_DIN;
                Assert.Equal(1.3, EC5_Factors.Ym(TimberType.Glulam));
                Assert.Equal(1.3, EC5_Factors.Ym(TimberType.Baubuche));
                Assert.Equal(1.3, EC5_Factors.Ym(TimberType.Softwood, isPackageMarked: true));
                Assert.Equal(2.0 / c24.Fvk, EC5_Factors.Kcr(c24), 4);
                Assert.Equal(2.5 / gl24.Fvk, EC5_Factors.Kcr(gl24), 4);
            }
            finally
            {
                EC5_Settings.ClearThreadOverrides();
            }
        }

        [Fact]
        public void Kmod_ShortTermInstantaneous_And_KcritGlulamBoost_And_HardwoodG005_SwitchByNA()
        {
            try
            {
                var gl24 = new MaterialTimberGlulam("GL24h");
                var cs = new CrossSectionRectangular(120, 600, gl24);

                // 1. UK_BS
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.UK_BS;
                Assert.Throws<ArgumentException>(() =>
                    EC5_Factors.Kmod(TimberType.Softwood, ServiceClass.SC1, LoadDuration.ShortTerm_Instantaneous));
                double kcritUk = EC5_Factors.Kcrit(gl24, cs, 5.0, FireCheck: false);
                var d30Shared = new MaterialTimberHardwood("D30");
                var csD30 = new CrossSectionRectangular(100, 500, d30Shared);
                Assert.Equal(690 * 0.84, d30Shared.G0_005, 4);
                double kcritD30Uk = EC5_Factors.Kcrit(d30Shared, csD30, 5.0, FireCheck: false);

                // 2. Germany_DIN (reusing d30Shared verifies G0_005 recalculates dynamically without stale caching)
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.Germany_DIN;
                double kmodDin = EC5_Factors.Kmod(TimberType.Softwood, ServiceClass.SC1, LoadDuration.ShortTerm_Instantaneous);
                Assert.Equal(1.0, kmodDin, 4);
                double kcritDin = EC5_Factors.Kcrit(gl24, cs, 5.0, FireCheck: false);
                Assert.True(kcritDin > kcritUk);
                Assert.Equal(690 * 2.0 / 3.0, d30Shared.G0_005, 4);
                double kcritD30Din = EC5_Factors.Kcrit(d30Shared, csD30, 5.0, FireCheck: false);
                Assert.True(kcritD30Din < kcritD30Uk);
            }
            finally
            {
                EC5_Settings.ClearThreadOverrides();
            }
        }

        [Fact]
        public void ExtendedInteractionChecks_SwitchByNA_Or_ExplicitOption()
        {
            try
            {
                var c24 = new MaterialTimberSoftwood("C24");
                var cs = new CrossSectionRectangular(100, 500, c24); // H/B = 5 >= 4

                // Under UK_BS (default UseExtendedInteractionChecks = false)
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.UK_BS;
                EC5_Settings.ThreadExtendedInteractionChecksOverride = false;

                double shearUk = EC5_CrossSectionCheck.Shear(1.0, 1.0, c24, 0.8, 1.3, false);
                double torUk = EC5_CrossSectionCheck.Torsion(1.2, 1.0, 1.0, cs, c24, 0.8, 1.3, false);
                double ltbUk = EC5_CrossSectionCheck.LateralTorsionalBuckling(8.0, 4.0, 2.0, 3.0, 3.0, 3.0, cs, c24, 0.8, 1.3);

                // Explicit extendedInteractions: true under UK_BS activates NA.54, NA.55, NA.60/61
                double shearExt = EC5_CrossSectionCheck.Shear(1.0, 1.0, c24, 0.8, 1.3, false, extendedInteractions: true);
                double torExt = EC5_CrossSectionCheck.Torsion(1.2, 1.0, 1.0, cs, c24, 0.8, 1.3, false, extendedInteractions: true);
                double ltbExt = EC5_CrossSectionCheck.LateralTorsionalBuckling(8.0, 4.0, 2.0, 3.0, 3.0, 3.0, cs, c24, 0.8, 1.3, extendedInteractions: true);

                Assert.Equal(2.0 * Math.Pow(shearUk, 2), shearExt, 5);
                Assert.True(torExt > torUk);
                Assert.True(ltbExt > ltbUk);

                // Signed negative shear and torsion stresses must return identical positive utilisations
                double negShearUk = EC5_CrossSectionCheck.Shear(-2.0, 0.0, c24, 0.8, 1.3, false);
                double posShearUk = EC5_CrossSectionCheck.Shear(2.0, 0.0, c24, 0.8, 1.3, false);
                Assert.True(negShearUk > 1.0);
                Assert.Equal(posShearUk, negShearUk, 8);

                double negTorUk = EC5_CrossSectionCheck.Torsion(-1.2, -1.0, -1.0, cs, c24, 0.8, 1.3, false);
                Assert.Equal(torUk, negTorUk, 8);

                // Under Germany_DIN, extended interactions are always active
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.Germany_DIN;
                Assert.True(EC5_Settings.ResolveExtendedInteractionChecks(perCallOverride: false));
            }
            finally
            {
                EC5_Settings.ClearThreadOverrides();
            }
        }

        [Fact]
        public void FastenerNail_And_BlockShear_RespectUKNA_And_DIN_Rules()
        {
            try
            {
                var c24 = new MaterialTimberSoftwood("C24");
                var osb = new MaterialPanelOSB("OSB3", 18);
                var nail = new FastenerNail(FastenerNail.NailTypes.Round, 4.0, 60, 600, predrilled: false, dHead: 10.0, fax: 3.0, fHead: 15.0, steelCapacity: 10000);
                var nailPredrilled = new FastenerNail(FastenerNail.NailTypes.Round, 4.0, 60, 600, predrilled: true, dHead: 10.0, fax: 3.0, fHead: 15.0, steelCapacity: 10000);
                var osbTimberConn = new TimberTimberSingleShear(nail, osb, 18, 0, c24, 60, 0, ropeEffect: false);

                // 1. UKNA §NA.2.9: SpecieSensitiveToSplitting ignored under UK_BS (7d), applied under Germany_DIN (14d)
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.UK_BS;
                nail.ComputeMinimumMinMemberThickness(c24.RhoK, SpecieSensitiveToSplitting: true);
                Assert.Equal(7 * 4.0, nail.MinMemberThickness, 4);

                nailPredrilled.ComputeEmbedmentStrength(osb, 0, 18);
                double fhkOsbUk = nailPredrilled.Fhk; // Base EC5 Eq 8.22: 65 * d^-0.7 * t^0.1
                Assert.Equal(65 * Math.Pow(4.0, -0.7) * Math.Pow(18.0, 0.1), fhkOsbUk, 4);

                nail.ComputeSpacings(0, osbTimberConn);
                Assert.Equal(15 * 4.0, nail.a3tmin, 4); // Table 8.2 timber end distance retained under UK_BS

                // 2. Germany_DIN: SpecieSensitiveToSplitting active, OSB predrilled NA.127 & OSB edge distances NA.13 (7d/3d)
                EC5_Settings.ActiveNationalAnnex = NationalAnnex.Germany_DIN;
                nail.ComputeMinimumMinMemberThickness(c24.RhoK, SpecieSensitiveToSplitting: true);
                Assert.Equal(14 * 4.0, nail.MinMemberThickness, 4);

                nailPredrilled.ComputeEmbedmentStrength(osb, 0, 18);
                Assert.Equal(50 * Math.Pow(4.0, -0.6) * Math.Pow(18.0, 0.2), nailPredrilled.Fhk, 4);

                nail.ComputeSpacings(0, osbTimberConn);
                Assert.Equal(7 * 4.0, nail.a3tmin, 4);
                Assert.Equal(3 * 4.0, nail.a3cmin, 4);

                // 3. UKNA §NA.3.1 Block Shear fastener-per-row threshold
                var bolt = new FastenerBolt(12, 800);
                var gl24 = new MaterialTimberGlulam("GL24h");
                var dblThick = new DoubleOuterSteelPlate(bolt, steelPlateThickness: 12, angle: 0, timber: gl24, timberThickness: 100, ropeEffect: false);

                EC5_Settings.ActiveNationalAnnex = NationalAnnex.UK_BS;
                Assert.False(EC5_ConnectionCheck.IsBlockShearCheckRequired(12.0, fastenersInRow: 4));
                Assert.True(EC5_ConnectionCheck.IsBlockShearCheckRequired(12.0, fastenersInRow: 5));
                Assert.False(EC5_ConnectionCheck.IsBlockShearCheckRequired(5.0, fastenersInRow: 9));
                Assert.True(EC5_ConnectionCheck.IsBlockShearCheckRequired(5.0, fastenersInRow: 10));
                Assert.Equal(0.0, EC5_ConnectionCheck.BlockShearUtilisation(50000, dblThick, 20, 300, 0.8, 1.3, fastenersInRow: 4));

                EC5_Settings.ActiveNationalAnnex = NationalAnnex.Germany_DIN;
                Assert.True(EC5_ConnectionCheck.IsBlockShearCheckRequired(12.0, fastenersInRow: 2));
            }
            finally
            {
                EC5_Settings.ClearThreadOverrides();
            }
        }
    }
}
