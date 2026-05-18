# Grasshopper File Comparison & Analysis Report

This report documents a comprehensive deep-dive comparison performed on all five `.gh` files inside the `GrasshopperDemo` folder. The node graphs and component structures were scanned programmatically by deserializing the binary files via Grasshopper's native serialization engine (`GH_IO.dll`) and decoding the internal Base64 C# script definitions.

---

## 📊 Summary of Grasshopper Definitions

| File Name | Size (KB) | Total Components | C# Script Components | Primary Role |
| :--- | :---: | :---: | :---: | :--- |
| **`TimberConnectionComponents_Combined.gh`** | 48.9 | 102 | **4** | Advanced connection geometric utilities (grid layout, edge offsets, elastic force distribution) |
| **`251014_TestingDesignKitHolz_Members.gh`** | 32.3 | 50 | **2** | Timber column & member verification under multiple load combinations |
| **`TestingDesignKitHolz_Connections_JTK.gh`** | 25.0 | 89 | **8** | Fastener shear and spacing unit-tests (Timber-Timber & Timber-Steel, Dowels & Bolts) |
| **`DemoStructuralDesignKit_Timber.gh`** | 20.8 | 48 | **3** | End-user demonstration definition for structural checks and connection capacities |
| **`TestingDesignKitHolz.gh`** | 11.1 | 16 | **2** | Baseline testing playground for simple connections and spacing checks |

---

## 🔍 Detailed Internal Component Breakdown

### 1. 🛠️ `TimberConnectionComponents_Combined.gh` (4 C# Components)
This definition contains generative geometric utilities that bridge raw Eurocode 5 equations with visual Rhino boundaries:
* **`C#` (Grid Generator):** Takes a target number of fixings, allowable spacings ($a_1, a_2$), a target point, and a connection boundary, and generates either a **staggered** or **aligned** optimal 3D grid layout centered near the target point.
* **`Version using HolzKit` (Edge Offset / Fixing Zone):** A smart geometric boundary helper. It takes a timber boundary rectangle, grain direction, fixing diameter, and a load vector, classifies each of the 4 timber edges according to EC5 grain loading rules (`a3t`, `a3c`, `a4t`, `a4c`), computes their exact spacing offsets, and **offsets the boundary inward** to output the shaded **"Allowable Fixing Zone"** (the geometric safe-zone for inserting fasteners).
* **`C#` (Elastic Force Distributor):** Distributes connection translation forces ($F_x, F_y, F_z$) and rotational moments ($M_x, M_y, M_z$) onto an arbitrary group of coordinate point fasteners by computing the group's geometric centroid, area moment of inertias ($I_{xx}, I_{yy}, I_{zz}$), and projecting the direct/flexural forces ($F = \frac{M \cdot r}{I}$) on each screw/bolt.
* **`Bolt_T-S-T`:** Calculates double shear steel-timber-steel connection capacities with central steel plates.

---

### 2. 🌲 `251014_TestingDesignKitHolz_Members.gh` (2 C# Components)
This definition focuses on member and column structural verifications:
* **`Timber Rect Column (v1)`:** An early member check that explicitly maps stresses inside the Grasshopper script directly, performing manual conditional checks for Clause 6.1.2 (tension), 6.1.4 (compression), 6.1.6 (bending), 6.1.7 (shear), 6.1.8 (torsion), 6.2.3 (tension+bending), 6.3.2 (buckling), and 6.3.3 (lateral torsional buckling).
* **`Timber Rect Column (v2)`:** An updated check utilizing a consolidated SDK function. It loops through multiple load duration and combination arrays and passes them directly to:
  ```csharp
  double util = EC5.EC5_MemberCheck.RectangularMemberCheck(
      crossSection, kmod, gamma_M, ley, lez, N_x[i], V_y[i], V_z[i], M_x[i], M_y[i], M_z[i], out report
  );
  ```
  This highlights a major refactoring step where custom section math was migrated from Grasshopper scripts into a neat, reusable library method (`EC5_MemberCheck.cs`).

---

### 3. 🧪 `TestingDesignKitHolz_Connections_JTK.gh` (8 C# Components)
Serves as the testing benchmark for connections. Each C# script isolates a specific shear plane and fastener archetype from the `StructuralDesignKitLibrary.Connections` namespace:
1. **`Dowel_T-T`:** Timber-Timber single shear connection (`TimberTimberSingleShear` using `FastenerDowel`).
2. **`Dowel_T-T-T`:** Timber-Timber-Timber double shear connection (`TimberTimberDoubleShear` using `FastenerDowel`).
3. **`Dowel_T-S-T`:** Double-shear connection with a central steel plate (`SingleInnerSteelPlate` using `FastenerDowel`).
4. **`Dowel_T-S`:** Single-shear connection with a central/single steel plate (`SingleInnerSteelPlate` using `FastenerDowel`).
5. **`Bolt_T-S-T` (Component A):** Double-shear connection with central steel plate (`SingleInnerSteelPlate` using `FastenerBolt`).
6. **`Bolt_T-S-T` (Component B):** Capacity verification checks using `FastenerBolt`.
7. **`Bolt`:** Pure boundary spacing calculator.
8. **`Bolt_T-S`:** Timber-Steel shear connection with outer steel plates (`SingleOuterSteelPlate` using `FastenerBolt`).

---

### 4. 📖 `DemoStructuralDesignKit_Timber.gh` & `TestingDesignKitHolz.gh` (3 & 2 C# Components)
These two files are compact playgrounds derived from the unit-tests above:
* They contain identical script snippets of **`Bolt`** (general geometric spacings) and **`Bolt_T-S`** (shear capacity for outer steel plates).
* The demo file adds a comprehensive **`MemberDesignEC5`** component which serves as the perfect tutorial for how to define sections, query material types, calculate stresses, and check them against Eurocode 5 limits.

---

## 💡 Key Architectural Takeaways
1. **Console Consolidation:** The development team has systematically worked to reduce script bloat in Grasshopper. Over time, manual equations inside the script components (e.g. column checks, spacing constants) were deprecated in favor of simple library methods like `RectangularMemberCheck(...)` and `conn.Capacity`.
2. **Geometric Tools:** `TimberConnectionComponents_Combined.gh` represents an extremely high-value addition, converting raw physical structural equations into visual, editable Rhino boundaries (the safe spacing boundaries and load distribution vectors).
