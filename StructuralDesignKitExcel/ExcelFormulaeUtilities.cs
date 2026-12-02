using ExcelDna.Integration;
using Microsoft.Office.Interop.Excel;
using StructuralDesignKitLibrary.EC5;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StructuralDesignKitExcel
{
    public static partial class ExcelFormulae
    {
        #region utilities
        [ExcelFunction(Description = "Return the active National Annex configured for the SDK library (e.g. UK_BS, Germany_DIN, Standard)",
            Name = "SDK.Settings.ActiveNationalAnnex",
            IsHidden = false,
            Category = "SDK.Utilities")]
        public static string ActiveNationalAnnex()
        {
            return EC5_Settings.ActiveNationalAnnex.ToString();
        }

        [ExcelFunction(Description = "Return the width b [mm] of a rectangular cross section tag",
            Name = "SDK.Utilities.GetCrossSectionWidth",
            IsHidden = false,
            Category = "SDK.Utilities")]
        public static double GetCrossSectionWidth([ExcelArgument(Description = "Cross section tag")] string crossSection)
        {
            return ExcelHelpers.CreateRectangularCrossSection(crossSection).B;
        }

        [ExcelFunction(Description = "Return the height h [mm] of a rectangular cross section tag",
            Name = "SDK.Utilities.GetCrossSectionHeight",
            IsHidden = false,
            Category = "SDK.Utilities")]
        public static double GetCrossSectionHeight([ExcelArgument(Description = "Cross section tag")] string crossSection)
        {
            return ExcelHelpers.CreateRectangularCrossSection(crossSection).H;
        }

        [ExcelFunction(Description = "Create a cross section tag",
            Name = "SDK.Utilities.CreateRectangularCrossSection",
            IsHidden = false,
            Category = "SDK.Utilities")]
        public static string CreateCrossSection([ExcelArgument(Description = "width")] double b, [ExcelArgument(Description = "height")] double h, string material)
        {
            return ExcelHelpers.CreateRectangularCrossSectionTag(b, h, ExcelHelpers.GetTimberMaterialFromTag(material));
        }


        [ExcelFunction(Description = "Create a Bolt tag",
            Name = "SDK.Utilities.CreateBoltTag",
            IsHidden = false,
            Category = "SDK.Utilities")]
        public static string CreateBoltTag(
            [ExcelArgument(Description = "Diameter of the fastener")] double diameter,
            [ExcelArgument(Description = "Tensile strength of the fasterner in N/mm²")] double fu)
        {
            return ExcelHelpers.GenerateBoltTag(diameter, fu);

        }

        [ExcelFunction(Description = "Create a Dowel tag",
            Name = "SDK.Utilities.CreateDowelTag",
            IsHidden = false,
            Category = "SDK.Utilities")]
        public static string CreateDowelTag(
            [ExcelArgument(Description = "Diameter of the fastener")] double diameter,
            [ExcelArgument(Description = "Tensile strength of the fasterner in N/mm²")] double fu)
        {
            return ExcelHelpers.GenerateDowelTag(diameter, fu);

        }
        #endregion
    }
}
