using System;
using System.Collections.Generic;
using Xunit;
using StructuralDesignKitLibrary.CrossSections;
using StructuralDesignKitLibrary.EC5;
using StructuralDesignKitLibrary.Materials;
using static StructuralDesignKitLibrary.EC5.EC5_Utilities;

namespace StructuraldesignKitTesting
{
    public class EC5ApprovedBugFixesTests
    {
        [Fact]
        public void Softwood_CLT_And_OSB_MaterialProperties_UseExactFloatingPointAndInPlaneShear()
        {
            var c16 = new MaterialTimberSoftwood("C16");
            var c18 = new MaterialTimberSoftwood("C18");
            Assert.Equal(500.0 * 2.0 / 3.0, c16.G0_005, 6);
            Assert.Equal(560.0 * 2.0 / 3.0, c18.G0_005, 6);

            var klh = new MaterialCLT(MaterialCLT.ProducerGrade.KLH);
            Assert.Equal(TimberType.Softwood, klh.Type);
            Assert.Equal(500.0 * 2.0 / 3.0, klh.G0_005InPlane, 6);
            Assert.Throws<NotImplementedException>(() => new MaterialCLT(MaterialCLT.ProducerGrade.StoraEnso));

            var osb = new MaterialPanelOSB("OSB3", 18);
            Assert.True(osb.G > 0);
            Assert.Equal(osb.G0meanInPlane, osb.G, 6);
        }

        [Fact]
        public void KhDensity_Kc90Limits_And_Kvol_MatchEC5()
        {
            var c24 = new MaterialTimberSoftwood("C24");
            var d30 = new MaterialTimberHardwood("D30");
            var gl24 = new MaterialTimberGlulam("GL24h");
            var denseHardwood = new MaterialTimberGeneric("D70_Custom", TimberType.Hardwood, 70, 70, 42, 0.6, 36, 12.0, 5.0, 0, 20000, 1330, 1250, 16800, 1050, 960, 800, 0.5, 0.55);

            // 2.1 Kh: solid timber with rho_k > 700 kg/m³ gets kh = 1.0 even when h < 150 mm (§3.2(3))
            Assert.Equal(1.0, EC5_Factors.Kh_Bending(denseHardwood, 100), 6);
            Assert.Equal(1.0, EC5_Factors.Kh_Tension(denseHardwood, 80, 100), 6);
            Assert.True(EC5_Factors.Kh_Bending(d30, 100) > 1.0);

            // 2.4 Kc90: glulam discrete support with l > 400mm or l1 < 2h drops kc,90 to 1.0 (§6.1.5(3)-(4))
            Assert.Equal(1.75, EC5_Factors.Kc90(gl24, supportType: 1), 4);
            Assert.Equal(1.75, EC5_Factors.Kc90(gl24, supportType: 1, l: 300, l1: 600, h: 250), 4);
            Assert.Equal(1.0, EC5_Factors.Kc90(gl24, supportType: 1, l: 450, l1: 600, h: 250), 4);
            Assert.Equal(1.0, EC5_Factors.Kc90(gl24, supportType: 0, l: 150, l1: 400, h: 250), 4);

            // 2.5 Kvol: 1.0 for solid softwood & hardwood; (0.01 / V)^0.2 <= 1.0 for glulam (§6.4.3 Eq. 6.51)
            Assert.Equal(1.0, EC5_Factors.Kvol(c24, 0.05, 0.20), 6);
            Assert.Equal(1.0, EC5_Factors.Kvol(d30, 0.05, 0.20), 6);
            Assert.Equal(Math.Pow(0.01 / 0.05, 0.2), EC5_Factors.Kvol(gl24, 0.05, 0.20), 6);
            Assert.Equal(1.0, EC5_Factors.Kvol(gl24, 0.005, 0.20), 6);
        }

        [Fact]
        public void RectangularMemberCheck_Fire_AcceptsStandardTimberAndUsesResidualSectionForKh()
        {
            var c24 = new MaterialTimberSoftwood("C24");
            // Cold h = 180mm (khy = 1.0), after 30 min 4-side charring h_res < 150mm (khy > 1.0)
            var csCold = new CrossSectionRectangular(160, 180, c24);
            List<string> fireReport;
            double fireUtil = EC5_MemberCheck.RectangularMemberCheck_Fire(
                csCold, 0.8, 1.3, 3.0, 3.0,
                fireMinutes: 30,
                sidesExposed: new List<bool> { true, true, true, true },
                Fx: 0, Fy: 0, Fz: 5.0, Mx: 0, My: 5.0, Mz: 0,
                out fireReport);

            Assert.True(fireUtil > 0);
            var residual = csCold.ComputeReducedCrossSection(30, true, true, true, true);
            double expectedResidualKhy = Math.Round(EC5_Factors.Kh_Bending(c24, residual.H), 2);
            Assert.True(expectedResidualKhy > 1.0);
            Assert.Contains(fireReport, line => line.Contains("khy=" + expectedResidualKhy));
        }
    }
}
