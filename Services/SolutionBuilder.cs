using System;
using System.Collections.Generic;

namespace TutorAiSystem.Services
{
    public interface ISolutionBuilder
    {
        string SupportedTemplateId { get; }
        StructuredSolution Build(Dictionary<string, object> parameters, string difficulty);
    }

    public static class SolutionBuilderRegistry
    {
        private static readonly Dictionary<string, ISolutionBuilder> _builders =
            new Dictionary<string, ISolutionBuilder>(StringComparer.OrdinalIgnoreCase);

        // Делегаты-строители (функциональная регистрация без создания отдельного класса)
        private static readonly Dictionary<string, Func<Dictionary<string, object>, string, StructuredSolution>> _functionBuilders =
            new Dictionary<string, Func<Dictionary<string, object>, string, StructuredSolution>>(StringComparer.OrdinalIgnoreCase);

        static SolutionBuilderRegistry()
        {
            Register(new MonicQuadraticSolutionBuilder());
            Register(new NonMonicQuadraticSolutionBuilder());
            Register(new IncompleteQuadraticFactorSolutionBuilder());
            Register(new IncompleteQuadraticSquareSolutionBuilder());
            Register(new VietaSumOfSquaresSolutionBuilder());
            Register(new VietaFractionSumSolutionBuilder());

            // Квадратные корни
            Register(new RootsMultiplicationDirectBuilder());
            Register(new RootsLikeRadicalsAddBuilder());
            Register(new RootsDenominatorRationalizationBuilder());
            Register(new PowersMixedBaseReductionBuilder());
            Register(new PowersSymbolicSimplifyBuilder());
            Register(new PowersSameBaseDivisionBuilder());

            Register(new LinearInequalitySignFlipBuilder());
            Register(new LinearInequalitySystemBuilder());
            Register(new LinearInequalityDoubleBuilder());

            Register(new InversePropCalcValueBuilder());
            Register(new InversePropFindKBuilder());
            Register(new InversePropIntersectionLineBuilder());
            Register("intervals-count-integers", BuildIntervalsCountIntegers);
            Register("intervals-intersection", BuildIntervalsIntersection);
            Register("intervals-from-inequality", BuildIntervalsFromInequality);

            Register("fractional-biquad-basic", BuildFractionalBiquadBasic);
            Register("fractional-biquad-medium", BuildFractionalBiquadMedium);
            Register("rational-reducible-composite-substitution", BuildRationalReducibleComposite);

            Register("biquadratic-basic", BuildBiquadraticBasic);
            Register("biquadratic-standard", BuildBiquadraticStandard);
            Register("biquadratic-hard-vieta", BuildBiquadraticHard);

            Register("integer-powers-standard-form", BuildIntegerStandardForm);
            Register("integer-powers-fraction-negative", BuildIntegerFractionNegative);
            Register("integer-powers-negative-product", BuildIntegerNegativeProduct);

            Register("word-quadratic-rectangle-area", BuildWordRectangleArea);
            Register("work-problems-joint", BuildWorkJoint);
            Register("work-problem-rate-difference", BuildWorkRateDifference);

            Register(new RationalFractionSameDenomAddBuilder());
            Register(new RationalFractionDiffSquaresBuilder());
            Register(new RationalFractionQuadraticReductionBuilder());

            // Полиномы, формулы сокращённого умножения, разложение на множители
            Register("poly-combine-like-terms", BuildPolyCombineLikeTerms);
            Register("poly-monom-times-binom", BuildPolyMonomTimesBinom);
            Register("monom-cube-division", BuildMonomCubeDivision);

            Register("mult-formula-square-binomial", BuildSquareBinomial);
            Register("mult-formula-diff-squares", BuildDifferenceSquares);
            Register("mult-formula-simplify-mix", BuildMultFormulaSimplifyMix);

            Register("factoring-common-monomial-direct", BuildFactoringCommonMonomial);
            Register("factoring-common-and-diff-squares", BuildFactoringCommonAndDiffSquares);
            Register("factoring-grouping-four-terms", BuildFactoringGroupingFourTerms);

            Register("linear-func-y-intercept", BuildLinearFuncYIntercept);
            Register("linear-func-find-zero", BuildLinearFuncFindZero);
            Register("linear-func-intersection-point", BuildLinearFuncIntersection);

            Register("linear-system-simple-sum-diff", BuildLinearSystemSimpleSumDiff);
            Register("linear-system-substitution", BuildLinearSystemSubstitution);
            Register("linear-system-multiplied-addition", BuildLinearSystemMultipliedAddition);

            // Геометрия: отрезки, углы, треугольники
            Register("measure-segment-direct-sum", BuildMeasureSegmentDirectSum);
            Register("measure-segment-ratio", BuildMeasureSegmentRatio);
            Register("measure-distance-between-midpoints", BuildMeasureDistanceBetweenMidpoints);

            Register("adjacent-angles-direct-sub", BuildAdjacentAnglesDirectSub);
            Register("adjacent-angles-ratio", BuildAdjacentAnglesRatio);
            Register("vertical-sum-three-angles", BuildVerticalSumThreeAngles);

            Register("parallel-secant-interior-angles", BuildParallelSecantInteriorAngles);
            Register("parallel-secant-alternate-sum", BuildParallelSecantAlternateSum);
            Register("parallel-secant-interior-ratio", BuildParallelSecantInteriorRatio);

            Register("triangle-external-angle", BuildTriangleExternalAngle);
            Register("triangle-isosceles-base-angle", BuildTriangleIsoscelesBaseAngle);
            Register("triangle-angles-ratio", BuildTriangleAnglesRatio);

            Register("triangle-isosceles-find-side", BuildTriangleIsoscelesFindSide);
            Register("triangle-isosceles-ratio-sides", BuildTriangleIsoscelesRatioSides);
            Register("triangle-isosceles-median-perimeter", BuildTriangleIsoscelesMedianPerimeter);

            Register("quadrilateral-parallelogram-bisector-perimeter", BuildQuadrilateralParallelogramBisectorPerimeter);
            Register("rhombus-perimeter-via-diagonals", BuildRhombusPerimeterViaDiagonals);
            Register("parallelogram-angles-adjacent-sum", BuildParallelogramAnglesAdjacentSum);

            // Средняя линия трапеции
            Register("midline-between-diagonals", BuildMidlineBetweenDiagonals);
            Register("midline-find-larger-base", BuildMidlineFindLargerBase);
            Register("midline-find-average", BuildMidlineFindAverage);

            // ----------------------------------------------------------------------
            // Темы 48–52
            // ----------------------------------------------------------------------

            Register("inscribed-central-angle-half", BuildInscribedCentralAngleHalf);
            Register("chords-intersection-theorem", BuildChordsIntersectionTheorem);
            Register("chords-angle-arcs-semisum", BuildChordsAngleArcsSemisum);

            Register("func-domain-simple-sqrt", BuildFuncDomainSimpleSqrt);
            Register("func-domain-sqrt-denominator", BuildFuncDomainSqrtDenominator);
            Register("func-domain-sqrt-and-fraction", BuildFuncDomainSqrtAndFraction);

            Register("radicals-n-direct-sum", BuildRadicalsNDirectSum);
            Register("radicals-n-product-and-sum", BuildRadicalsNProductAndSum);
            Register("radicals-n-extract-multiplier", BuildRadicalsNExtractMultiplier);

            Register("volumes-cylinder-direct", BuildVolumesCylinderDirect);
            Register("volumes-cone-volume", BuildVolumesConeVolume);
            Register("volumes-sphere-surface", BuildVolumesSphereSurface);

            Register("vectors-space-points-distance", BuildVectorsSpacePointsDistance);
            Register("vectors-space-length", BuildVectorsSpaceLength);
            Register("vectors-space-dot-product", BuildVectorsSpaceDotProduct);

            // Геометрия: прямоугольник, квадрат
            Register("geom-rect-area-direct", BuildGeomRectAreaDirect);
            Register("geom-rect-area-via-perimeter", BuildGeomRectAreaViaPerimeter);
            Register("geom-rect-square-equal-area", BuildGeomRectSquareEqualArea);

            // Координатная плоскость
            Register("coord-plane-rect-area", BuildCoordPlaneRectArea);
            Register("coord-plane-midpoint", BuildCoordPlaneMidpoint);
            Register("coord-plane-quadrant-lookup", BuildCoordPlaneQuadrantLookup);

            // Пропорциональное деление
            Register("prop-div-two-parts-direct", BuildPropDivTwoPartsDirect);
            Register("prop-div-three-parts", BuildPropDivThreeParts);
            Register("prop-div-difference-given", BuildPropDivDifferenceGiven);

            // Касательные к окружности
            Register("tangent-segments-equal", BuildTangentSegmentsEqual);
            Register("geom07-circle-tangent-pythagoras", BuildCircleTangentPythagoras);
            Register("tangent-angle-sixty-degrees", BuildTangentAngleSixtyDegrees);

            // ----------------------------------------------------------------------
            // Новый пакет: площади через синус, правильные многоугольники,
            // рациональные степени, перпендикуляр и проекция, многогранники
            // ----------------------------------------------------------------------

            Register("triangle-area-via-sine", BuildTriangleAreaViaSine);
            Register("area-parallelogram-via-sine", BuildAreaParallelogramViaSine);
            Register("area-heron-formula", BuildAreaHeronFormula);

            Register("regular-hexagon-perimeter", BuildRegularHexagonPerimeter);
            Register("regular-polygon-interior-angle", BuildRegularPolygonInteriorAngle);
            Register("regular-triangle-side-circumradius", BuildRegularTriangleSideCircumradius);

            Register("rational-powers-single-eval", BuildRationalPowersSingleEval);
            Register("rational-powers-sum", BuildRationalPowersSum);
            Register("rational-powers-negative-fractional", BuildRationalPowersNegativeFractional);

            Register("perp-projection-definition", BuildPerpProjectionDefinition);
            Register("perp-projectile-length-medium", BuildPerpProjectileLengthMedium);
            Register("perp-ttp-square-distance", BuildPerpTtpSquareDistance);

            Register("polyhedra-parallelepiped-diagonal", BuildPolyhedraParallelepipedDiagonal);
            Register("polyhedra-prism-lateral-surface", BuildPolyhedraPrismLateralSurface);
            Register("polyhedra-prism-right-triangle-volume", BuildPolyhedraPrismRightTriangleVolume);

            // Линейные строители
            Register("linear-eq-standard", BuildLinearEquationSolution);
            Register("linear-system-standard", BuildLinearSystemSolution);

            Register("nat-ops-reverse-guess", BuildNatOpsReverseGuess);
            Register("nat-ops-order-brackets", BuildNatOpsOrderBrackets);
            Register("nat-ops-assoc-addition", BuildNatOpsAssocAddition);
            Register("nat-ops-assoc-multiplication", BuildNatOpsAssocMultiplication);

            Register("rounding-reverse-bounds", BuildRoundingReverseBounds);
            Register("rounding-cascade-nines", BuildRoundingCascadeNines);
            Register("rounding-direct-hundreds", BuildRoundingDirectHundreds);

            Register("rational-ops-module-and-cube", BuildRationalOpsModuleAndCube);
            Register("rational-ops-mult-div-signs", BuildRationalOpsMultDivSigns);
            Register("rational-ops-add-negatives", BuildRationalOpsAddNegatives);

            Register("fract-mixed-multi-tier", BuildFractMixedMultiTier);
            Register("fract-mixed-bracket-convert", BuildFractMixedBracketConvert);
            Register("fract-mixed-simple-add", BuildFractMixedSimpleAdd);

            Register("monom-cube-division", BuildMonomCubeDivision);
            Register("poly-monom-times-binom", BuildPolyMonomTimesBinom);
            Register("poly-combine-like-terms", BuildPolyCombineLikeTerms);

            // Пакет 70–74: числовые промежутки, степени,
            // нелинейные системы, тригонометрия и производная.

            Register(
                "intervals-from-inequality",
                (p, d) => BuildIntervalsSolution("intervals-from-inequality", p, d));

            Register(
                "intervals-intersection",
                (p, d) => BuildIntervalsSolution("intervals-intersection", p, d));

            Register(
                "intervals-count-integers",
                (p, d) => BuildIntervalsSolution("intervals-count-integers", p, d));

            Register(
                "integer-powers-standard-form",
                (p, d) => BuildIntegerPowersSolution("integer-powers-standard-form", p, d));

            Register(
                "integer-powers-fraction-negative",
                (p, d) => BuildIntegerPowersSolution("integer-powers-fraction-negative", p, d));

            Register(
                "integer-powers-negative-product",
                (p, d) => BuildIntegerPowersSolution("integer-powers-negative-product", p, d));

            Register(
                "nonlinear-system-parabola-line",
                (p, d) => BuildNonlinearSystemSolution("nonlinear-system-parabola-line", p, d));

            Register(
                "nonlinear-system-vieta",
                (p, d) => BuildNonlinearSystemSolution("nonlinear-system-vieta", p, d));

            Register(
                "nonlinear-system-circle-line",
                (p, d) => BuildNonlinearSystemSolution("nonlinear-system-circle-line", p, d));

            Register(
                "trig-basic-table-angle",
                (p, d) => BuildTrigBasicSolution("trig-basic-table-angle", p, d));

            Register(
                "trig-basic-reduction-formulas",
                (p, d) => BuildTrigBasicSolution("trig-basic-reduction-formulas", p, d));

            Register(
                "trig-basic-obtuse-cos-from-sin",
                (p, d) => BuildTrigBasicSolution("trig-basic-obtuse-cos-from-sin", p, d));

            Register(
                "func-analysis-critical-point",
                (p, d) => BuildFuncAnalysisSolution("func-analysis-critical-point", p, d));

            Register(
                "func-analysis-find-max",
                (p, d) => BuildFuncAnalysisSolution("func-analysis-find-max", p, d));

            Register(
                "func-analysis-find-min",
                (p, d) => BuildFuncAnalysisSolution("func-analysis-find-min", p, d));

            // Пакет 75–79.

            // 75. Логарифмическая функция
            Register("log-func-domain-simple",
                (p, d) => BuildLogFunctionSolution("log-func-domain-simple", p, d));
            Register("log-func-domain-linear",
                (p, d) => BuildLogFunctionSolution("log-func-domain-linear", p, d));
            Register("log-func-domain-quadratic",
                (p, d) => BuildLogFunctionSolution("log-func-domain-quadratic", p, d));

            // 76. Тела вращения
            Register("revolution-cylinder-axis-section",
                (p, d) => BuildRevolutionBodiesSolution("revolution-cylinder-axis-section", p, d));
            Register("revolution-cone-generatrix",
                (p, d) => BuildRevolutionBodiesSolution("revolution-cone-generatrix", p, d));
            Register("revolution-cylinder-parallel-section",
                (p, d) => BuildRevolutionBodiesSolution("revolution-cylinder-parallel-section", p, d));

            // 77. Задачи на сумму и разность
            Register("word-parts-sum-diff-direct",
                (p, d) => BuildSumDiffPartsSolution("word-parts-sum-diff-direct", p, d));
            Register("word-parts-multiple-times",
                (p, d) => BuildSumDiffPartsSolution("word-parts-multiple-times", p, d));
            Register("word-parts-transfer-equal",
                (p, d) => BuildSumDiffPartsSolution("word-parts-transfer-equal", p, d));

            // 78. Формулы движения
            Register("motion-single-object-direct",
                (p, d) => BuildMotionFormulasSolution("motion-single-object-direct", p, d));
            Register("motion-towards-each-other",
                (p, d) => BuildMotionFormulasSolution("motion-towards-each-other", p, d));
            Register("motion-river-upstream",
                (p, d) => BuildMotionFormulasSolution("motion-river-upstream", p, d));

            // 79. Десятичные дроби
            Register("dec-ops-add-simple",
                (p, d) => BuildDecOpsSolution("dec-ops-add-simple", p, d));
            Register("dec-ops-brackets-two-step",
                (p, d) => BuildDecOpsSolution("dec-ops-brackets-two-step", p, d));
            Register("dec-ops-sub-from-integer",
                (p, d) => BuildDecOpsSolution("dec-ops-sub-from-integer", p, d));

            // ============================================================
            // ПАКЕТ 80–84
            // ============================================================

            // 80. Деление с остатком
            Register("div-rem-find-dividend",
                (p, d) => BuildDivRemainderSolution("div-rem-find-dividend", p, d));
            Register("div-rem-floor-lookup",
                (p, d) => BuildDivRemainderSolution("div-rem-floor-lookup", p, d));
            Register("div-rem-ceil-transport",
                (p, d) => BuildDivRemainderSolution("div-rem-ceil-transport", p, d));

            // 81. Признаки делимости
            Register("divisibility-by-nine",
                (p, d) => BuildDivisibilitySolution("divisibility-by-nine", p, d));
            Register("divisibility-by-four",
                (p, d) => BuildDivisibilitySolution("divisibility-by-four", p, d));
            Register("divisibility-combined-2-3-5",
                (p, d) => BuildDivisibilitySolution("divisibility-combined-2-3-5", p, d));

            // 82. НОД и НОК
            Register("gcd-two-numbers",
                (p, d) => BuildGcdLcmSolution("gcd-two-numbers", p, d));
            Register("lcm-two-composite-numbers",
                (p, d) => BuildGcdLcmSolution("lcm-two-composite-numbers", p, d));
            Register("lcm-periodic-schedule",
                (p, d) => BuildGcdLcmSolution("lcm-periodic-schedule", p, d));

            // 83. Уравнения
            Register("eq-single-step-addition",
                (p, d) => BuildMath05EquationSolution("eq-single-step-addition", p, d));
            Register("eq-bracket-multiplier",
                (p, d) => BuildMath05EquationSolution("eq-bracket-multiplier", p, d));
            Register("eq-nested-bracket-three-step",
                (p, d) => BuildMath05EquationSolution("eq-nested-bracket-three-step", p, d));

            // 84. Обыкновенные дроби
            Register("fract-same-denom-add",
                (p, d) => BuildFractionsBasicSolution("fract-same-denom-add", p, d));
            Register("fract-sub-from-whole",
                (p, d) => BuildFractionsBasicSolution("fract-sub-from-whole", p, d));
            Register("fract-part-of-remainder-story",
                (p, d) => BuildFractionsBasicSolution("fract-part-of-remainder-story", p, d));

            // ============================================================
            // ПАКЕТ 85–89
            // ============================================================

            // 85. Степень числа: квадрат и куб
            Register("powers-direct-subtraction",
                (p, d) => BuildNaturalPowersSolution("powers-direct-subtraction", p, d));
            Register("powers-multistep",
                (p, d) => BuildNaturalPowersSolution("powers-multistep", p, d));
            Register("powers-difference-cubes",
                (p, d) => BuildNaturalPowersSolution("powers-difference-cubes", p, d));

            // 86. Умножение и деление десятичных дробей
            Register("dec-mult-power-ten",
                (p, d) => BuildDecimalMultDivSolution("dec-mult-power-ten", p, d));
            Register("dec-mult-two-decimals",
                (p, d) => BuildDecimalMultDivSolution("dec-mult-two-decimals", p, d));
            Register("dec-div-by-decimal-shift",
                (p, d) => BuildDecimalMultDivSolution("dec-div-by-decimal-shift", p, d));

            // 87. Проценты
            Register("pct-find-whole-by-part",
                (p, d) => BuildPercentsBasicSolution("pct-find-whole-by-part", p, d));
            Register("pct-ratio-two-numbers",
                (p, d) => BuildPercentsBasicSolution("pct-ratio-two-numbers", p, d));
            Register("pct-find-from-percentage-of-number",
                (p, d) => BuildPercentsBasicSolution("pct-find-from-percentage-of-number", p, d));

            // 88. Задачи на проценты
            Register("pct-task-direct-percentage-find",
                (p, d) => BuildPercentTasksSolution("pct-task-direct-percentage-find", p, d));
            Register("pct-task-find-total-by-story-part",
                (p, d) => BuildPercentTasksSolution("pct-task-find-total-by-story-part", p, d));
            Register("pct-task-successive-price-change",
                (p, d) => BuildPercentTasksSolution("pct-task-successive-price-change", p, d));

            // 89. Пропорции
            Register("prop-direct-integer",
                (p, d) => BuildProportionsSolution("prop-direct-integer", p, d));
            Register("prop-decimal-terms",
                (p, d) => BuildProportionsSolution("prop-decimal-terms", p, d));
            Register("prop-binomial-numerator",
                (p, d) => BuildProportionsSolution("prop-binomial-numerator", p, d));

            // ============================================================
            // ПАКЕТ 90–94
            // ============================================================

            // 90. Прямая и обратная пропорциональность
            Register("prop-dep-inverse-workers-add",
                (p, d) => BuildPropDependenceSolution("prop-dep-inverse-workers-add", p, d));
            Register("prop-dep-inverse-speed-time",
                (p, d) => BuildPropDependenceSolution("prop-dep-inverse-speed-time", p, d));
            Register("prop-dep-direct-recipe",
                (p, d) => BuildPropDependenceSolution("prop-dep-direct-recipe", p, d));

            // 91. Окружность и круг
            Register("circle-ring-area",
                (p, d) => BuildMath06CircleGeometrySolution("circle-ring-area", p, d));
            Register("circle-wheel-revolutions",
                (p, d) => BuildMath06CircleGeometrySolution("circle-wheel-revolutions", p, d));
            Register("circle-direct-area",
                (p, d) => BuildMath06CircleGeometrySolution("circle-direct-area", p, d));

            // 92. Уравнения со скобками
            Register("eq-brackets-two-groups-minus",
                (p, d) => BuildMath06EquationBracketsSolution("eq-brackets-two-groups-minus", p, d));
            Register("eq-brackets-single-expand-transfer",
                (p, d) => BuildMath06EquationBracketsSolution("eq-brackets-single-expand-transfer", p, d));
            Register("eq-brackets-single-step-negative",
                (p, d) => BuildMath06EquationBracketsSolution("eq-brackets-single-step-negative", p, d));

            // 93. Рациональные выражения
            Register("rational-expressions-four-operations",
                (p, d) => BuildRationalExpressionsSolution("rational-expressions-four-operations", p, d));
            Register("rational-expressions-different-denominators",
                (p, d) => BuildRationalExpressionsSolution("rational-expressions-different-denominators", p, d));
            Register("rational-expressions-basic-cancel",
                (p, d) => BuildRationalExpressionsSolution("rational-expressions-basic-cancel", p, d));

            // 94. Дробно-рациональные уравнения
            Register("rational-equations-substitution",
                (p, d) => BuildRationalEquationsSolution("rational-equations-substitution", p, d));
            Register("rational-equations-quadratic-odz",
                (p, d) => BuildRationalEquationsSolution("rational-equations-quadratic-odz", p, d));
            Register("rational-equations-zero-fraction",
                (p, d) => BuildRationalEquationsSolution("rational-equations-zero-fraction", p, d));

            // ============================================================
            // ПАКЕТ 95–99
            // ============================================================

            // 95. Квадратичная функция
            Register("quad-func-find-zeros",
                (p, d) => BuildQuadraticFunctionSolution("quad-func-find-zeros", p, d));
            Register("quad-func-vertex",
                (p, d) => BuildQuadraticFunctionSolution("quad-func-vertex", p, d));
            Register("quad-func-extremum",
                (p, d) => BuildQuadraticFunctionSolution("quad-func-extremum", p, d));

            // 96. Квадратные неравенства
            Register("quad-ineq-incomplete-strict",
                (p, d) => BuildQuadraticInequalitySolution("quad-ineq-incomplete-strict", p, d));
            Register("quad-ineq-interval",
                (p, d) => BuildQuadraticInequalitySolution("quad-ineq-interval", p, d));
            Register("quad-ineq-negative-leading-coeff",
                (p, d) => BuildQuadraticInequalitySolution("quad-ineq-negative-leading-coeff", p, d));

            // 97. Метод интервалов
            Register("interval-method-simple-product",
                (p, d) => BuildIntervalMethodSolution("interval-method-simple-product", p, d));
            Register("interval-method-rational",
                (p, d) => BuildIntervalMethodSolution("interval-method-rational", p, d));
            Register("interval-method-even-power",
                (p, d) => BuildIntervalMethodSolution("interval-method-even-power", p, d));

            // 98. Прогрессии
            Register("unified-arith-prog-find-term",
                (p, d) => BuildProgressionsUnifiedSolution("unified-arith-prog-find-term", p, d));
            Register("unified-arith-prog-sum-first-n",
                (p, d) => BuildProgressionsUnifiedSolution("unified-arith-prog-sum-first-n", p, d));
            Register("unified-geom-prog-infinite-sum",
                (p, d) => BuildProgressionsUnifiedSolution("unified-geom-prog-infinite-sum", p, d));

            // 99. Задачи на смеси и сплавы
            Register("mix-alloy-ratio-parts",
                (p, d) => BuildComplexWordProblemsSolution("mix-alloy-ratio-parts", p, d));
            Register("mix-alloy-concentration",
                (p, d) => BuildComplexWordProblemsSolution("mix-alloy-concentration", p, d));
            Register("mix-alloy-dilution-water",
                (p, d) => BuildComplexWordProblemsSolution("mix-alloy-dilution-water", p, d));

            // ============================================================
            // ПАКЕТ 100–104
            // ============================================================

            // 100. Тригонометрические функции
            Register("trig-func-range-sin",
                (p, d) => BuildTrigFunctionsSolution("trig-func-range-sin", p, d));
            Register("trig-func-period-cos",
                (p, d) => BuildTrigFunctionsSolution("trig-func-period-cos", p, d));
            Register("trig-func-parity",
                (p, d) => BuildTrigFunctionsSolution("trig-func-parity", p, d));

            // 101. Тригонометрические формулы
            Register("trig-formula-double-angle-eval",
                (p, d) => BuildTrigFormulasSolution("trig-formula-double-angle-eval", p, d));
            Register("trig-formula-simplify-square",
                (p, d) => BuildTrigFormulasSolution("trig-formula-simplify-square", p, d));
            Register("trig-formula-main-identity",
                (p, d) => BuildTrigFormulasSolution("trig-formula-main-identity", p, d));

            // 102. Обратные тригонометрические функции
            Register("inverse-trig-composition-cos-arcsin",
                (p, d) => BuildInverseTrigSolution("inverse-trig-composition-cos-arcsin", p, d));
            Register("inverse-trig-negative-args",
                (p, d) => BuildInverseTrigSolution("inverse-trig-negative-args", p, d));
            Register("inverse-trig-tabular-sum",
                (p, d) => BuildInverseTrigSolution("inverse-trig-tabular-sum", p, d));

            // 103. Тригонометрические уравнения
            Register("trig-eq-quadratic-substitution",
                (p, d) => BuildTrigonometricEquationSolution("trig-eq-quadratic-substitution", p, d));
            Register("trig-eq-simple-cos",
                (p, d) => BuildTrigonometricEquationSolution("trig-eq-simple-cos", p, d));
            Register("trig-eq-simple-sin",
                (p, d) => BuildTrigonometricEquationSolution("trig-eq-simple-sin", p, d));

            // 104. Геометрический и физический смысл производной
            Register("derivative-meaning-tangent-angle",
                (p, d) => BuildDerivativeMeaningSolution("derivative-meaning-tangent-angle", p, d));
            Register("derivative-meaning-slope",
                (p, d) => BuildDerivativeMeaningSolution("derivative-meaning-slope", p, d));
            Register("derivative-meaning-physics-velocity",
                (p, d) => BuildDerivativeMeaningSolution("derivative-meaning-physics-velocity", p, d));

            // ============================================================
            // ПАКЕТ 105–109
            // ============================================================

            // 105. Правила дифференцирования
            Register("derivative-power-rule",
                (p, d) => BuildDerivativeRulesSolution("derivative-power-rule", p, d));
            Register("derivative-value-at-point",
                (p, d) => BuildDerivativeRulesSolution("derivative-value-at-point", p, d));
            Register("derivative-product-rule",
                (p, d) => BuildDerivativeRulesSolution("derivative-product-rule", p, d));

            // 106. Аксиомы стереометрии
            Register("stereometry-three-points-axiom",
                (p, d) => BuildStereometryAxiomsSolution("stereometry-three-points-axiom", p, d));
            Register("stereometry-axioms-planes-count",
                (p, d) => BuildStereometryAxiomsSolution("stereometry-axioms-planes-count", p, d));
            Register("stereometry-lines-count",
                (p, d) => BuildStereometryAxiomsSolution("stereometry-lines-count", p, d));

            // 107. Скрещивающиеся прямые
            Register("skew-lines-perpendicular-edges",
                (p, d) => BuildSkewLinesSolution("skew-lines-perpendicular-edges", p, d));
            Register("skew-lines-face-diagonal-and-edge",
                (p, d) => BuildSkewLinesSolution("skew-lines-face-diagonal-and-edge", p, d));
            Register("skew-lines-cube-diagonals-angle",
                (p, d) => BuildSkewLinesSolution("skew-lines-cube-diagonals-angle", p, d));

            // 108. Параллельность прямой и плоскости
            Register("parallel-line-plane-equidistant-property",
                (p, d) => BuildParallelLinePlaneSolution("parallel-line-plane-equidistant-property", p, d));
            Register("parallel-line-plane-parallelogram-edge",
                (p, d) => BuildParallelLinePlaneSolution("parallel-line-plane-parallelogram-edge", p, d));
            Register("parallel-line-plane-similarity",
                (p, d) => BuildParallelLinePlaneSolution("parallel-line-plane-similarity", p, d));

            // 109. Параллельность плоскостей
            Register("parallel-planes-equal-segments",
                (p, d) => BuildParallelPlanesSolution("parallel-planes-equal-segments", p, d));
            Register("parallel-planes-similarity-medium",
                (p, d) => BuildParallelPlanesSolution("parallel-planes-similarity-medium", p, d));
            Register("parallel-planes-similarity-full-segments",
                (p, d) => BuildParallelPlanesSolution("parallel-planes-similarity-full-segments", p, d));

            // ============================================================
            // ПАКЕТ 110–114
            // ============================================================

            // 110. Перпендикулярность прямой и плоскости
            Register("perp-line-plane-three-perpendiculars",
                (p, d) => BuildPerpLinePlaneSolution("perp-line-plane-three-perpendiculars", p, d));
            Register("perp-line-plane-distance-medium",
                (p, d) => BuildPerpLinePlaneSolution("perp-line-plane-distance-medium", p, d));
            Register("perp-line-plane-definition",
                (p, d) => BuildPerpLinePlaneSolution("perp-line-plane-definition", p, d));

            // 111. Углы в пространстве
            Register("space-angles-three-cosines",
                (p, d) => BuildSpaceAnglesSolution("space-angles-three-cosines", p, d));
            Register("space-angles-inclined-line",
                (p, d) => BuildSpaceAnglesSolution("space-angles-inclined-line", p, d));
            Register("space-angles-cube-face-diagonal",
                (p, d) => BuildSpaceAnglesSolution("space-angles-cube-face-diagonal", p, d));

            // 112. Расстояния в пространстве
            Register("space-distances-point-to-triangle",
                (p, d) => BuildSpaceDistancesSolution("space-distances-point-to-triangle", p, d));
            Register("space-distances-line-to-plane",
                (p, d) => BuildSpaceDistancesSolution("space-distances-line-to-plane", p, d));
            Register("space-distances-cube-planes",
                (p, d) => BuildSpaceDistancesSolution("space-distances-cube-planes", p, d));

            // 113. Сечения многогранников
            Register("cross-sections-cube-diagonal",
                (p, d) => BuildCrossSectionsSolution("cross-sections-cube-diagonal", p, d));
            Register("cross-sections-cube-diagonal-medium",
                (p, d) => BuildCrossSectionsSolution("cross-sections-cube-diagonal-medium", p, d));
            Register("cross-sections-pyramid-half",
                (p, d) => BuildCrossSectionsSolution("cross-sections-pyramid-half", p, d));

            // 114. Показательная функция
            Register("exp-func-max-value-quadratic",
                (p, d) => BuildExponentialFunctionSolution("exp-func-max-value-quadratic", p, d));
            Register("exp-func-min-value",
                (p, d) => BuildExponentialFunctionSolution("exp-func-min-value", p, d));
            Register("exp-func-range-shift",
                (p, d) => BuildExponentialFunctionSolution("exp-func-range-shift", p, d));

            // ============================================================
            // ПАКЕТ 115–119
            // ============================================================

            // 115. Показательные уравнения
            Register("exp-eq-quadratic-substitution",
                (p, d) => BuildExponentialEquationSolution("exp-eq-quadratic-substitution", p, d));
            Register("exp-eq-factor-out",
                (p, d) => BuildExponentialEquationSolution("exp-eq-factor-out", p, d));
            Register("exp-eq-same-base",
                (p, d) => BuildExponentialEquationSolution("exp-eq-same-base", p, d));

            // 116. Показательные неравенства
            Register("exp-ineq-quadratic-substitution",
                (p, d) => BuildExponentialInequalitySolution("exp-ineq-quadratic-substitution", p, d));
            Register("exp-ineq-base-less-than-one",
                (p, d) => BuildExponentialInequalitySolution("exp-ineq-base-less-than-one", p, d));
            Register("exp-ineq-base-greater-than-one",
                (p, d) => BuildExponentialInequalitySolution("exp-ineq-base-greater-than-one", p, d));

            // 117. Логарифмы: свойства и вычисления
            Register("log-calc-main-identity",
                (p, d) => BuildLogCalculationSolution("log-calc-main-identity", p, d));
            Register("log-calc-difference-rule",
                (p, d) => BuildLogCalculationSolution("log-calc-difference-rule", p, d));
            Register("log-calc-direct-definition",
                (p, d) => BuildLogCalculationSolution("log-calc-direct-definition", p, d));

            // 118. Логарифмические уравнения
            Register("log-eq-quadratic-substitution",
                (p, d) => BuildLogarithmicEquationSolution("log-eq-quadratic-substitution", p, d));
            Register("log-eq-sum-with-odz",
                (p, d) => BuildLogarithmicEquationSolution("log-eq-sum-with-odz", p, d));
            Register("log-eq-definition",
                (p, d) => BuildLogarithmicEquationSolution("log-eq-definition", p, d));

            // 119. Логарифмические неравенства
            Register("log-ineq-base-less-than-one",
                (p, d) => BuildLogarithmicInequalitySolution("log-ineq-base-less-than-one", p, d));
            Register("log-ineq-base-greater-than-one",
                (p, d) => BuildLogarithmicInequalitySolution("log-ineq-base-greater-than-one", p, d));
            Register("log-ineq-simple-strict",
                (p, d) => BuildLogarithmicInequalitySolution("log-ineq-simple-strict", p, d));

            // ============================================================
            // ПАКЕТ 120–124
            // ============================================================

            // 120–124. Иррациональные уравнения
            Register("irrational-eq-simple-square", BuildIrrationalEquationSolution);
            Register("irrational-eq-linear-inner", BuildIrrationalEquationSolution);
            Register("irrational-eq-root-equals-linear", BuildIrrationalEquationSolution);

            // 120–124. Уравнения с параметрами
            Register("parameters-quadratic-single-root", BuildParametersSolution);
            Register("parameters-linear-no-roots", BuildParametersSolution);
            Register("parameters-infinite-roots", BuildParametersSolution);

            // 120–124. Многогранники
            Register("polyhedra-prism-right-triangle-volume", BuildPolyhedraSolution);
            Register("polyhedra-prism-lateral-surface", BuildPolyhedraSolution);
            Register("polyhedra-parallelepiped-diagonal", BuildPolyhedraSolution);

            // 120–124. Площади поверхностей и объёмы
            Register("volumes-sphere-surface", BuildVolumesSurfacesSolution);
            Register("volumes-cone-volume", BuildVolumesSurfacesSolution);
            Register("volumes-cylinder-direct", BuildVolumesSurfacesSolution);

            // 120–124. Комбинации геометрических тел
            Register("body-combinations-sphere-cuboid", BuildBodyCombinationsSolution);
            Register("body-combinations-prism-in-cylinder", BuildBodyCombinationsSolution);
            Register("body-combinations-ball-cube", BuildBodyCombinationsSolution);

            // Пакет 125–129: степенная функция
            Register("power-function-value-basic", BuildPowerFunctionSolution);
            Register("power-function-domain-medium", BuildPowerFunctionSolution);
            Register("power-function-domain-combined", BuildPowerFunctionSolution);

            // Пакет 125–129: пирамида
            Register("pyramid-volume-via-apothem", BuildPyramidSolution);
            Register("pyramid-lateral-surface-regular", BuildPyramidSolution);
            Register("pyramid-direct-volume", BuildPyramidSolution);

            // Пакет 125–129: конус
            Register("cone-total-surface", BuildConeSolution);
            Register("cone-lateral-surface-pyth", BuildConeSolution);
            Register("cone-direct-volume", BuildConeSolution);

            // Пакет 125–129: сфера и шар
            Register("sphere-plane-section-area", BuildSphereBallSolution);
            Register("sphere-ball-volume-exact", BuildSphereBallSolution);
            Register("sphere-surface-area-direct", BuildSphereBallSolution);

            // Пакет 125–129: правильные многогранники
            Register("regular-polyhedra-tetrahedron-surface", BuildRegularPolyhedraSolution);
            Register("regular-polyhedra-euler-dodecahedron", BuildRegularPolyhedraSolution);
            Register("regular-polyhedra-cube-edges", BuildRegularPolyhedraSolution);

            // Пакет 130–134: рациональные выражения
            Register("rational-expressions-basic-cancel", BuildRationalExpressionsSolution);
            Register("rational-expressions-different-denominators", BuildRationalExpressionsSolution);
            Register("rational-expressions-four-operations", BuildRationalExpressionsSolution);

            // Пакет 130–134: рациональные уравнения
            Register("rational-equations-zero-fraction", BuildRationalEquationsSolution);
            Register("rational-equations-quadratic-odz", BuildRationalEquationsSolution);
            Register("rational-equations-substitution", BuildRationalEquationsSolution);

            // Пакет 130–134: рациональные дроби
            Register("rational-fraction-same-denom-add", BuildRationalFractionSolution);
            Register("rational-fraction-diff-squares", BuildRationalFractionSolution);
            Register("rational-fraction-quadratic-reduction", BuildRationalFractionSolution);

            // Пакет 130–134: прямоугольный треугольник с углом 30°
            Register("right-triangle-30-find-hyp", BuildRightTriangle30Solution);
            Register("right-triangle-30-find-leg", BuildRightTriangle30Solution);
            Register("right-triangle-30-sum-sides", BuildRightTriangle30Solution);

            // Пакет 130–134: теорема Пифагора
            Register("pythagoras-find-hypotenuse", BuildPythagorasSolution);
            Register("pythagoras-find-leg", BuildPythagorasSolution);
            Register("pythagoras-altitude-to-hypotenuse", BuildPythagorasSolution);

            // Пакет 135–139: окружность и круг
            Register("circle-inscribed-rectangle-area", BuildCircleGeometrySolution);
            Register("circle-chord-triangle-perimeter", BuildCircleGeometrySolution);
            Register("circle-diameter-radius", BuildCircleGeometrySolution);

            // Пакет 135–139: касательная к окружности
            Register("circle-tangent-external-common-tangent", BuildCircleTangentSolution);
            Register("geom08-circle-tangent-external-point-pyth", BuildCircleTangentSolution);
            Register("circle-tangent-radius-perpendicular", BuildCircleTangentSolution);

            // Пакет 135–139: вписанные и описанные окружности треугольника
            Register("inscribed-circumscribed-euler", BuildInscribedCircumscribedSolution);
            Register("inscribed-circumscribed-isosceles", BuildInscribedCircumscribedSolution);
            Register("inscribed-circumscribed-right-triangle", BuildInscribedCircumscribedSolution);

            // Пакет 135–139: окружности и четырёхугольники
            Register("circles-quad-right-trapezoid", BuildCirclesQuadrilateralsSolution);
            Register("circles-quad-isosceles-trapezoid", BuildCirclesQuadrilateralsSolution);
            Register("circles-quad-opposite-angle", BuildCirclesQuadrilateralsSolution);

            // Пакет 135–139: иррациональные уравнения
            Register("irrational-two-squarings", BuildAlg10IrrationalEquationSolution);
            Register("irrational-square-check", BuildAlg10IrrationalEquationSolution);
            Register("irrational-basic", BuildAlg10IrrationalEquationSolution);
        }

        public static StructuredSolution BuildCircleGeometrySolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи об окружности и круге",
                Difficulty = difficulty
            };

            if (tid == "circle-inscribed-rectangle-area")
            {
                int r = Convert.ToInt32(p["radius"]);
                int a = Convert.ToInt32(p["side1"]);
                int b = Convert.ToInt32(p["side2"]);
                int d = 2 * r;

                sol.AddStep(
                    "Диаметр окружности",
                    null,
                    $"d=2R=2\\cdot{r}={d}",
                    "Диагональ прямоугольника, вписанного в окружность, является диаметром окружности.");

                sol.AddStep(
                    "Нахождение второй стороны",
                    null,
                    $"b=\\sqrt{{d^2-a^2}}"
                        + $"=\\sqrt{{{d}^2-{a}^2}}={b}",
                    "По теореме Пифагора выразим неизвестную сторону прямоугольника.");

                sol.AddStep(
                    "Площадь прямоугольника",
                    null,
                    $"S=ab={a}\\cdot{b}={a * b}",
                    "Площадь прямоугольника равна произведению его сторон.");
            }
            else if (tid == "circle-chord-triangle-perimeter")
            {
                int r = Convert.ToInt32(p["radius"]);
                int chord = Convert.ToInt32(p["chord"]);

                sol.AddStep(
                    "Равенство радиусов",
                    null,
                    $"OA=OB={r}",
                    "Все радиусы одной окружности равны.");

                sol.AddStep(
                    "Периметр треугольника",
                    null,
                    $"P=OA+OB+AB={r}+{r}+{chord}={2 * r + chord}",
                    "Сложим длины двух радиусов и хорды.");
            }
            else
            {
                int diameter = Convert.ToInt32(p["diameter"]);

                sol.AddStep(
                    "Связь диаметра и радиуса",
                    null,
                    "d=2R",
                    "Диаметр окружности вдвое больше её радиуса.");

                sol.AddStep(
                    "Нахождение радиуса",
                    null,
                    $"R=\\frac{{d}}{{2}}=\\frac{{{diameter}}}{{2}}"
                        + $"={diameter / 2}",
                    "Разделим диаметр пополам.");
            }

            sol.AddStep("Ответ", null, answer, "Запишем найденную величину.");

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildCircleTangentSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о касательной к окружности",
                Difficulty = difficulty
            };

            if (tid == "circle-tangent-external-common-tangent")
            {
                int r1 = Convert.ToInt32(p["r1"]);
                int r2 = Convert.ToInt32(p["r2"]);
                int tangent = Convert.ToInt32(p["tangent"]);

                int centers = r1 + r2;
                int delta = r1 - r2;

                sol.AddStep(
                    "Расстояние между центрами",
                    null,
                    $"O_1O_2={r1}+{r2}={centers}",
                    "При внешнем касании расстояние между центрами равно сумме радиусов.");

                sol.AddStep(
                    "Разность радиусов",
                    null,
                    $"{r1}-{r2}={delta}",
                    "Разность радиусов образует один из катетов прямоугольного треугольника.");

                sol.AddStep(
                    "Теорема Пифагора",
                    null,
                    $"AB^2={centers}^2-{delta}^2"
                        + $"={centers * centers}-{delta * delta}"
                        + $"={centers * centers - delta * delta}",
                    "Отрезок общей внешней касательной является вторым катетом.");

                sol.AddStep(
                    "Длина касательной",
                    null,
                    $"AB=\\sqrt{{{centers * centers - delta * delta}}}"
                        + $"={tangent}",
                    "Извлечём квадратный корень.");
            }
            else if (tid == "geom08-circle-tangent-external-point-pyth")
            {
                int r = Convert.ToInt32(p["radius"]);
                int tangent = Convert.ToInt32(p["tangent"]);
                int distance = Convert.ToInt32(p["distance"]);

                sol.AddStep(
                    "Перпендикулярность радиуса и касательной",
                    null,
                    "OA\\perp MA",
                    "Радиус, проведённый в точку касания, перпендикулярен касательной.");

                sol.AddStep(
                    "Теорема Пифагора",
                    null,
                    $"OM=\\sqrt{{OA^2+MA^2}}"
                        + $"=\\sqrt{{{r}^2+{tangent}^2}}"
                        + $"=\\sqrt{{{r * r + tangent * tangent}}}",
                    "Найдём расстояние от центра окружности до внешней точки.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"OM={distance}",
                    "Извлечём квадратный корень.");
            }
            else
            {
                sol.AddStep(
                    "Свойство касательной",
                    null,
                    "OA\\perp AB",
                    "Радиус, проведённый в точку касания, перпендикулярен касательной.");

                sol.AddStep(
                    "Величина угла",
                    null,
                    "\\angle OAB=90^\\circ",
                    "Перпендикулярные прямые образуют прямой угол.");
            }

            sol.AddStep("Ответ", null, answer, "Запишем результат.");

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildInscribedCircumscribedSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о вписанной и описанной окружностях",
                Difficulty = difficulty
            };

            if (tid == "inscribed-circumscribed-euler")
            {
                int a = Convert.ToInt32(p["a"]);
                int b = Convert.ToInt32(p["b"]);
                int c = Convert.ToInt32(p["c"]);

                int r = Convert.ToInt32(p["r"]);
                int R = Convert.ToInt32(p["R"]);

                sol.AddStep(
                    "Нахождение гипотенузы",
                    null,
                    $"c=\\sqrt{{{a}^2+{b}^2}}={c}",
                    "Вычислим гипотенузу прямоугольного треугольника по теореме Пифагора.");

                sol.AddStep(
                    "Радиус описанной окружности",
                    null,
                    $"R=\\frac{{c}}{{2}}=\\frac{{{c}}}{{2}}={R}",
                    "В прямоугольном треугольнике радиус описанной окружности равен половине гипотенузы.");

                sol.AddStep(
                    "Радиус вписанной окружности",
                    null,
                    $"r=\\frac{{a+b-c}}{{2}}"
                        + $"=\\frac{{{a}+{b}-{c}}}{{2}}={r}",
                    "Используем формулу радиуса вписанной окружности прямоугольного треугольника.");

                sol.AddStep(
                    "Формула Эйлера",
                    null,
                    $"OI^2=R(R-2r)={R}({R}-2\\cdot{r})",
                    "Квадрат расстояния между центрами вписанной и описанной окружностей равен R(R − 2r).");

                sol.AddStep(
                    "Нахождение расстояния",
                    null,
                    $"OI=\\sqrt{{{R * (R - 2 * r)}}}={answer}",
                    "Извлечём квадратный корень.");
            }
            else if (tid == "inscribed-circumscribed-isosceles")
            {
                int side = Convert.ToInt32(p["side"]);
                int baseLength = Convert.ToInt32(p["base"]);
                int height = Convert.ToInt32(p["height"]);
                int radius = Convert.ToInt32(p["radius"]);

                int halfBase = baseLength / 2;
                int area = baseLength * height / 2;
                int semiperimeter = side + baseLength / 2;

                sol.AddStep(
                    "Высота треугольника",
                    null,
                    $"h=\\sqrt{{{side}^2-{halfBase}^2}}={height}",
                    "Высота равнобедренного треугольника делит основание пополам и образует прямоугольный треугольник.");

                sol.AddStep(
                    "Площадь треугольника",
                    null,
                    $"S=\\frac{{1}}{{2}}{baseLength}\\cdot{height}={area}",
                    "Вычислим площадь треугольника.");

                sol.AddStep(
                    "Полупериметр",
                    null,
                    $"p=\\frac{{{side}+{side}+{baseLength}}}{{2}}={semiperimeter}",
                    "Найдём полупериметр треугольника.");

                sol.AddStep(
                    "Радиус вписанной окружности",
                    null,
                    $"r=\\frac{{S}}{{p}}=\\frac{{{area}}}{{{semiperimeter}}}={radius}",
                    "Радиус вписанной окружности равен отношению площади треугольника к полупериметру.");
            }
            else
            {
                int hypotenuse = Convert.ToInt32(p["hypotenuse"]);
                int radius = Convert.ToInt32(p["radius"]);

                sol.AddStep(
                    "Свойство описанной окружности",
                    null,
                    "R=\\frac{c}{2}",
                    "Радиус описанной окружности прямоугольного треугольника равен половине гипотенузы.");

                sol.AddStep(
                    "Подстановка гипотенузы",
                    null,
                    $"R=\\frac{{{hypotenuse}}}{{2}}={radius}",
                    "Разделим длину гипотенузы пополам.");
            }

            sol.AddStep("Ответ", null, answer, "Запишем найденное значение.");

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildCirclesQuadrilateralsSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи об окружностях и четырёхугольниках",
                Difficulty = difficulty
            };

            if (tid == "circles-quad-right-trapezoid")
            {
                int m = Convert.ToInt32(p["segment1"]);
                int n = Convert.ToInt32(p["segment2"]);
                int h = Convert.ToInt32(p["height"]);
                int longSide = m + n;
                int delta = Convert.ToInt32(p["baseDifference"]);
                int baseSum = Convert.ToInt32(p["baseSum"]);

                sol.AddStep(
                    "Радиус вписанной окружности",
                    null,
                    $"r=\\sqrt{{mn}}=\\sqrt{{{m}\\cdot{n}}}=2",
                    "Для касательных отрезков на боковой стороне используется соотношение r² = mn.");

                sol.AddStep(
                    "Высота трапеции",
                    null,
                    $"h=2r=2\\cdot2={h}",
                    "Вписанная окружность касается обоих параллельных оснований, поэтому высота равна диаметру окружности.");

                sol.AddStep(
                    "Разность оснований",
                    null,
                    $"d=\\sqrt{{{longSide}^2-{h}^2}}={delta}",
                    "Используем теорему Пифагора для прямоугольного треугольника, образованного боковой стороной.");

                sol.AddStep(
                    "Сумма оснований",
                    null,
                    $"a+b={baseSum}",
                    "У описанного четырёхугольника суммы противоположных сторон равны.");

                sol.AddStep(
                    "Основания трапеции",
                    null,
                    $"a=\\frac{{{baseSum}+{delta}}}{{2}}=6,"
                        + $"\\quad b=\\frac{{{baseSum}-{delta}}}{{2}}=3",
                    "Решим систему, используя сумму и разность оснований.");

                sol.AddStep(
                    "Площадь трапеции",
                    null,
                    $"S=\\frac{{a+b}}{{2}}h"
                        + $"=\\frac{{6+3}}{{2}}\\cdot{h}={answer}",
                    "Подставим основания и высоту в формулу площади трапеции.");
            }
            else if (tid == "circles-quad-isosceles-trapezoid")
            {
                int a = Convert.ToInt32(p["base1"]);
                int b = Convert.ToInt32(p["base2"]);
                int leg = Convert.ToInt32(p["leg"]);
                int height = Convert.ToInt32(p["height"]);

                sol.AddStep(
                    "Свойство описанной трапеции",
                    null,
                    $"2l=a+b={a}+{b}",
                    "У четырёхугольника, описанного около окружности, суммы противоположных сторон равны.");

                sol.AddStep(
                    "Длина боковой стороны",
                    null,
                    $"l=\\frac{{{a}+{b}}}{{2}}={leg}",
                    "В равнобедренной трапеции боковые стороны равны.");

                sol.AddStep(
                    "Высота трапеции",
                    null,
                    $"h=\\sqrt{{l^2-\\left(\\frac{{b-a}}{{2}}\\right)^2}}"
                        + $"=\\sqrt{{{leg}^2-\\left(\\frac{{{b}-{a}}}{{2}}\\right)^2}}"
                        + $"={height}",
                    "Половина разности оснований и высота образуют с боковой стороной прямоугольный треугольник.");

                sol.AddStep(
                    "Площадь трапеции",
                    null,
                    $"S=\\frac{{a+b}}{{2}}h"
                        + $"=\\frac{{{a}+{b}}}{{2}}\\cdot{height}={answer}",
                    "Подставим значения в формулу площади трапеции.");
            }
            else
            {
                int angle = Convert.ToInt32(p["angle"]);
                int oppositeAngle = 180 - angle;

                sol.AddStep(
                    "Свойство вписанного четырёхугольника",
                    null,
                    "\\angle A+\\angle C=180^\\circ",
                    "Сумма противоположных углов вписанного в окружность четырёхугольника равна 180°.");

                sol.AddStep(
                    "Нахождение противоположного угла",
                    null,
                    $"\\angle C=180^\\circ-{angle}^\\circ={oppositeAngle}^\\circ",
                    "Вычтем известный угол из 180°.");
            }

            sol.AddStep("Ответ", null, answer, "Запишем результат вычисления.");

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildAlg10IrrationalEquationSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение иррационального уравнения",
                Difficulty = difficulty
            };

            if (tid == "irrational-two-squarings")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x\\ge\\frac{2}{3}",
                    "Подкоренные выражения должны быть неотрицательными.");

                sol.AddStep(
                    "Первое возведение в квадрат",
                    null,
                    "\\sqrt{x+3}+\\sqrt{3x-2}=\\sqrt{4x+5}",
                    "Возведём обе части равенства в квадрат и раскроем квадрат суммы.");

                sol.AddStep(
                    "Выделение радикала",
                    null,
                    "4x+1+2\\sqrt{(x+3)(3x-2)}=4x+5",
                    "Раскроем скобки в подкоренном произведении и упростим равенство.");

                sol.AddStep(
                    "Упрощение",
                    null,
                    "\\sqrt{(x+3)(3x-2)}=2",
                    "Сократим одинаковые слагаемые и разделим обе части на два.");

                sol.AddStep(
                    "Второе возведение в квадрат",
                    null,
                    "(x+3)(3x-2)=4"
                        + "\\implies 3x^2+7x-10=0",
                    "Возведём оставшийся радикал в квадрат и приведём подобные слагаемые.");

                sol.AddStep(
                    "Решение квадратного уравнения",
                    null,
                    "(3x+10)(x-1)=0"
                        + "\\implies x=-\\frac{10}{3}\\;\\text{или}\\;x=1",
                    "Разложим квадратный трёхчлен на множители.");

                sol.AddStep(
                    "Проверка ОДЗ",
                    null,
                    "x\\ge\\frac23\\implies x=1",
                    "Корень −10/3 нарушает ОДЗ. Корень 1 удовлетворяет исходному уравнению.");
            }
            else if (tid == "irrational-square-check")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x-1\\ge0\\implies x\\ge1",
                    "Правая часть исходного уравнения должна быть неотрицательной.");

                sol.AddStep(
                    "Возведение в квадрат",
                    null,
                    "2x^2-3x-5=(x-1)^2",
                    "Возведём обе части в квадрат.");

                sol.AddStep(
                    "Преобразование",
                    null,
                    "x^2-x-6=0",
                    "Раскроем скобки и перенесём все слагаемые в левую часть.");

                sol.AddStep(
                    "Факторизация",
                    null,
                    "(x-3)(x+2)=0"
                        + "\\implies x=3\\;\\text{или}\\;x=-2",
                    "Разложим квадратное уравнение на множители.");

                sol.AddStep(
                    "Проверка",
                    null,
                    "x\\ge1\\implies x=3",
                    "Корень −2 нарушает ОДЗ, поэтому остаётся x = 3.");
            }
            else
            {
                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    "\\sqrt{x}=3",
                    "Запишем уравнение с квадратным корнем.");

                sol.AddStep(
                    "Возведение в квадрат",
                    null,
                    "x=3^2=9",
                    "Возведём обе части уравнения в квадрат.");

                sol.AddStep(
                    "Проверка",
                    null,
                    "\\sqrt9=3",
                    "Подстановка подтверждает равенство.");
            }

            sol.AddStep("Ответ", null, answer, "Запишем допустимое решение.");

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildRationalExpressionsSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Преобразование рациональных выражений",
                Difficulty = difficulty
            };

            if (tid == "rational-expressions-basic-cancel")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "2a\\ne0\\implies a\\ne0",
                    "Знаменатель дроби не должен равняться нулю.");

                sol.AddStep(
                    "Сокращение числовых коэффициентов",
                    null,
                    "\\frac{4a^2}{2a}=2a",
                    "Разделим коэффициент 4 на 2 и сократим a² на a при a ≠ 0.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получено упрощённое выражение.");
            }
            else if (tid == "rational-expressions-different-denominators")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x-1\\ne0,\\quad x+1\\ne0",
                    "Оба знаменателя должны быть ненулевыми.");

                sol.AddStep(
                    "Общий знаменатель",
                    null,
                    "\\frac{1}{x-1}+\\frac{2}{x+1}"
                        + "=\\frac{x+1+2(x-1)}{(x-1)(x+1)}",
                    "Приведём дроби к общему знаменателю.");

                sol.AddStep(
                    "Раскрытие скобок",
                    null,
                    "\\frac{x+1+2x-2}{x^2-1}"
                        + "=\\frac{3x-1}{x^2-1}",
                    "Приведём подобные слагаемые и используем формулу разности квадратов.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получено рациональное выражение без сокращения исходного знаменателя.");
            }
            else
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x\\ne3,\\quad x\\ne-3",
                    "Исходные знаменатели не должны равняться нулю.");

                sol.AddStep(
                    "Разложение на множители",
                    null,
                    "x^2-9=(x-3)(x+3),"
                        + "\\quad x^2-6x+9=(x-3)^2",
                    "Используем формулы разности квадратов и квадрата разности.");

                sol.AddStep(
                    "Упрощение произведения дробей",
                    null,
                    "\\frac{(x-3)(x+3)}{(x-3)^2}"
                        + "\\cdot\\frac{x-3}{x+3}=1",
                    "Сократим общие множители при соблюдении ОДЗ.");

                sol.AddStep(
                    "Объединение оставшихся дробей",
                    null,
                    "1+\\frac{4}{x+3}-\\frac{2}{x+3}"
                        + "=1+\\frac{2}{x+3}",
                    "Сложим дроби с одинаковым знаменателем.");

                sol.AddStep(
                    "Приведение к одной дроби",
                    null,
                    "1+\\frac{2}{x+3}=\\frac{x+5}{x+3}",
                    "Приведём единицу к общему знаменателю и сложим числители.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получено упрощённое выражение при исходных ограничениях.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildRationalEquationsSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение дробно-рациональных уравнений",
                Difficulty = difficulty
            };

            if (tid == "rational-equations-zero-fraction")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x-3\\ne0\\implies x\\ne3",
                    "Знаменатель дроби не может быть нулевым.");

                sol.AddStep(
                    "Условие равенства дроби нулю",
                    null,
                    "\\frac{x^2-9}{x-3}=0"
                        + "\\implies x^2-9=0",
                    "Дробь равна нулю, если числитель равен нулю, а знаменатель не равен нулю.");

                sol.AddStep(
                    "Решение квадратного уравнения",
                    null,
                    "(x-3)(x+3)=0"
                        + "\\implies x=3\\;\\text{или}\\;x=-3",
                    "Разложим разность квадратов на множители.");

                sol.AddStep(
                    "Исключение постороннего корня",
                    null,
                    "x=3\\;\\text{не подходит, так как}\\;x\\ne3",
                    "Корень x = 3 нарушает ОДЗ исходного уравнения.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Оставляем единственный допустимый корень.");
            }
            else if (tid == "rational-equations-quadratic-odz")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x-1\\ne0\\implies x\\ne1",
                    "Знаменатель исходной дроби не должен обращаться в ноль.");

                sol.AddStep(
                    "Умножение на знаменатель",
                    null,
                    "\\frac{x^2-3x+2}{x-1}=2"
                        + "\\implies x^2-3x+2=2x-2",
                    "Умножим обе части уравнения на x − 1 с учётом ОДЗ.");

                sol.AddStep(
                    "Перенос слагаемых",
                    null,
                    "x^2-5x+4=0",
                    "Перенесём все слагаемые в левую часть.");

                sol.AddStep(
                    "Разложение на множители",
                    null,
                    "(x-1)(x-4)=0"
                        + "\\implies x=1\\;\\text{или}\\;x=4",
                    "Найдём корни квадратного уравнения.");

                sol.AddStep(
                    "Проверка корней",
                    null,
                    "x=1\\;\\text{исключается};\\quad x=4\\;\\text{допустим}",
                    "Первый корень нарушает ОДЗ, второй удовлетворяет исходному уравнению.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем допустимый корень.");
            }
            else
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x^2+2x=x(x+2)\\ne0"
                        + "\\implies x\\ne0,\\quad x\\ne-2",
                    "Знаменатель исходных дробей не должен равняться нулю.");

                sol.AddStep(
                    "Объединение дробей",
                    null,
                    "\\frac{1}{x^2+2x}"
                        + "+\\frac{3}{x^2+2x}=1"
                        + "\\implies \\frac{4}{x^2+2x}=1",
                    "Сложим дроби с одинаковым знаменателем.");

                sol.AddStep(
                    "Получение квадратного уравнения",
                    null,
                    "\\frac{4}{x^2+2x}=1"
                        + "\\implies x^2+2x=4",
                    "Умножим обе части на ненулевой знаменатель.");

                sol.AddStep(
                    "Решение квадратного уравнения",
                    null,
                    "x^2+2x-4=0,\\quad D=2^2-4\\cdot1\\cdot(-4)=20",
                    "Вычислим дискриминант.");

                sol.AddStep(
                    "Вычисление корней",
                    null,
                    "x=\\frac{-2\\pm\\sqrt{20}}{2}"
                        + "=-1\\pm\\sqrt5",
                    "Подставим дискриминант в формулу корней.");

                sol.AddStep(
                    "Проверка ОДЗ",
                    null,
                    "x_1=-1-\\sqrt5,\\quad x_2=-1+\\sqrt5",
                    "Оба корня отличны от 0 и −2, поэтому оба допустимы.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем оба действительных корня.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildRationalFractionSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Преобразование рациональных дробей",
                Difficulty = difficulty
            };

            if (tid == "rational-fraction-same-denom-add")
            {
                int aNum = Convert.ToInt32(p["aNum"]);
                int bNum = Convert.ToInt32(p["bNum"]);

                sol.AddStep(
                    "Исходное выражение",
                    null,
                    $"\\frac{{{aNum}x}}{{x-3}}"
                        + $"+\\frac{{{bNum}x}}{{x-3}}",
                    "Знаменатели дробей совпадают.");

                sol.AddStep(
                    "Сложение числителей",
                    null,
                    $"\\frac{{{aNum}x+{bNum}x}}{{x-3}}"
                        + $"=\\frac{{{aNum + bNum}x}}{{x-3}}",
                    "При сложении дробей с одинаковыми знаменателями складываем числители, сохраняя знаменатель.");

                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x\\ne3",
                    "Знаменатель исходных дробей должен быть ненулевым.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем полученную дробь.");
            }
            else if (tid == "rational-fraction-diff-squares")
            {
                int coeff = Convert.ToInt32(p["coeff"]);
                int k = Convert.ToInt32(p["k"]);

                sol.AddStep(
                    "Разложение числителя",
                    null,
                    $"{coeff}x-{coeff * k}={coeff}(x-{k})",
                    "Вынесем общий множитель за скобки.");

                sol.AddStep(
                    "Разложение знаменателя",
                    null,
                    $"x^2-{k * k}=(x-{k})(x+{k})",
                    "Используем формулу разности квадратов.");

                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    $"x\\ne{k},\\quad x\\ne-{k}",
                    "Оба значения исключаются из исходной области определения.");

                sol.AddStep(
                    "Сокращение дроби",
                    null,
                    $"\\frac{{{coeff}(x-{k})}}"
                        + $"{{(x-{k})(x+{k})}}"
                        + $"=\\frac{{{coeff}}}{{x+{k}}}",
                    "Сократим общий множитель x − k, сохраняя ограничения исходной дроби.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем результат сокращения.");
            }
            else
            {
                int r1 = Convert.ToInt32(p["r1"]);
                int r2 = Convert.ToInt32(p["r2"]);
                int sum = r1 + r2;
                int product = r1 * r2;

                sol.AddStep(
                    "Разложение числителя",
                    null,
                    $"x^2-{sum}x+{product}"
                        + $"=(x-{r1})(x-{r2})",
                    "Подберём множители, сумма соответствующих чисел которых равна коэффициенту при x, а произведение — свободному члену.");

                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    $"x\\ne{r1}",
                    "Знаменатель исходной дроби не должен равняться нулю.");

                sol.AddStep(
                    "Сокращение дроби",
                    null,
                    $"\\frac{{(x-{r1})(x-{r2})}}{{x-{r1}}}"
                        + $"=x-{r2}",
                    "Сократим общий множитель x − r1 при соблюдении ОДЗ.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем полученное выражение.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildRightTriangle30Solution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о прямоугольном треугольнике",
                Difficulty = difficulty
            };

            if (tid == "right-triangle-30-find-hyp")
            {
                int leg = Convert.ToInt32(p["leg"]);
                int hyp = Convert.ToInt32(p["hyp"]);

                sol.AddStep(
                    "Свойство угла 30°",
                    null,
                    "a=\\frac{c}{2}",
                    "В прямоугольном треугольнике катет, лежащий против угла 30°, равен половине гипотенузы.");

                sol.AddStep(
                    "Выражение гипотенузы",
                    null,
                    $"c=2a=2\\cdot{leg}={hyp}",
                    "Умножим известный катет на два.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получена длина гипотенузы.");
            }
            else if (tid == "right-triangle-30-find-leg")
            {
                int leg = Convert.ToInt32(p["leg"]);
                int hyp = Convert.ToInt32(p["hyp"]);

                sol.AddStep(
                    "Свойство угла 30°",
                    null,
                    "a=\\frac{c}{2}",
                    "Катет против угла 30° равен половине гипотенузы.");

                sol.AddStep(
                    "Подстановка гипотенузы",
                    null,
                    $"a=\\frac{{{hyp}}}{{2}}={leg}",
                    "Поделим известную гипотенузу на два.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем найденный катет.");
            }
            else
            {
                int leg = Convert.ToInt32(p["leg"]);
                int hyp = Convert.ToInt32(p["hyp"]);
                int sumSides = Convert.ToInt32(p["sumSides"]);

                sol.AddStep(
                    "Связь меньшего катета и гипотенузы",
                    null,
                    $"a=\\frac{{c}}{{2}},\\quad a+c={sumSides}",
                    "Меньший катет равен половине гипотенузы, а их сумма известна.");

                sol.AddStep(
                    "Подстановка",
                    null,
                    $"\\frac{{c}}{{2}}+c={sumSides}",
                    "Заменим меньший катет через гипотенузу.");

                sol.AddStep(
                    "Решение линейного уравнения",
                    null,
                    $"\\frac{{3c}}{{2}}={sumSides}"
                        + $"\\implies c=\\frac{{2\\cdot{sumSides}}}{{3}}={hyp}",
                    "Сложим подобные слагаемые и выразим гипотенузу.");

                sol.AddStep(
                    "Проверка",
                    null,
                    $"\\frac{{{hyp}}}{{2}}+{hyp}={sumSides}",
                    "Подстановка найденной гипотенузы подтверждает условие.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем длину гипотенузы.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildPythagorasSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи с использованием теоремы Пифагора",
                Difficulty = difficulty
            };

            if (tid == "pythagoras-find-hypotenuse")
            {
                int a = Convert.ToInt32(p["a"]);
                int b = Convert.ToInt32(p["b"]);
                int c = Convert.ToInt32(p["c"]);

                sol.AddStep(
                    "Теорема Пифагора",
                    null,
                    "c^2=a^2+b^2",
                    "Квадрат гипотенузы равен сумме квадратов катетов.");

                sol.AddStep(
                    "Подстановка катетов",
                    null,
                    $"c=\\sqrt{{{a}^2+{b}^2}}"
                        + $"=\\sqrt{{{a * a}+{b * b}}}"
                        + $"=\\sqrt{{{a * a + b * b}}}",
                    "Подставим известные длины и вычислим сумму квадратов.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"c={c}",
                    "Извлечём квадратный корень.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем длину гипотенузы.");
            }
            else if (tid == "pythagoras-find-leg")
            {
                int leg = Convert.ToInt32(p["leg"]);
                int givenLeg = Convert.ToInt32(p["givenLeg"]);
                int hyp = Convert.ToInt32(p["hyp"]);

                sol.AddStep(
                    "Теорема Пифагора",
                    null,
                    "a^2+b^2=c^2",
                    "Сумма квадратов катетов равна квадрату гипотенузы.");

                sol.AddStep(
                    "Выражение неизвестного катета",
                    null,
                    $"b^2={hyp}^2-{givenLeg}^2"
                        + $"={hyp * hyp}-{givenLeg * givenLeg}"
                        + $"={hyp * hyp - givenLeg * givenLeg}",
                    "Вычтем квадрат известного катета из квадрата гипотенузы.");

                sol.AddStep(
                    "Извлечение квадратного корня",
                    null,
                    $"b=\\sqrt{{{hyp * hyp - givenLeg * givenLeg}}}={leg}",
                    "Длина стороны положительна, поэтому берём положительный квадратный корень.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем длину неизвестного катета.");
            }
            else
            {
                int a = Convert.ToInt32(p["a"]);
                int b = Convert.ToInt32(p["b"]);
                int c = Convert.ToInt32(p["c"]);
                int numerator = a * b;

                sol.AddStep(
                    "Нахождение гипотенузы",
                    null,
                    $"c=\\sqrt{{{a}^2+{b}^2}}"
                        + $"=\\sqrt{{{a * a + b * b}}}={c}",
                    "Применим теорему Пифагора к катетам исходного треугольника.");

                sol.AddStep(
                    "Формула высоты к гипотенузе",
                    null,
                    "h=\\frac{ab}{c}",
                    "Приравняем выражения площади: ab/2 = ch/2.");

                sol.AddStep(
                    "Подстановка",
                    null,
                    $"h=\\frac{{{a}\\cdot{b}}}{{{c}}}"
                        + $"=\\frac{{{numerator}}}{{{c}}}",
                    "Подставим катеты и найденную гипотенузу.");

                sol.AddStep(
                    "Упрощение дроби",
                    null,
                    answer,
                    "Сократим дробь, если числитель и знаменатель имеют общий множитель.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем высоту, опущенную на гипотенузу.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildPowerFunctionSolution(
    Dictionary<string, object> p,
    string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Исследование степенной функции",
                Difficulty = difficulty
            };

            if (tid == "power-function-value-basic")
            {
                int x = Convert.ToInt32(p["x"]);

                sol.AddStep(
                    "Подстановка аргумента",
                    null,
                    $"f({x})={x}^{{3/2}}",
                    "Подставим заданное значение аргумента в формулу функции.");

                sol.AddStep(
                    "Преобразование степени",
                    null,
                    $" {x}^{{3/2}}=(\\sqrt{{{x}}})^3",
                    "Используем правило: a^(m/n)=(корень n-й степени из a)^m.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"(\\sqrt{{{x}}})^3=2^3=8",
                    "Вычислим квадратный корень и возведём результат в куб.");

            }
            else if (tid == "power-function-domain-medium")
            {
                sol.AddStep(
                    "Область определения первого слагаемого",
                    null,
                    "x^2-5x+4=(x-1)(x-4)\\ge0",
                    "Знаменатель дробного показателя степени чётный, поэтому основание должно быть неотрицательным.");

                sol.AddStep(
                    "Решение неравенства",
                    null,
                    "x\\in(-\\infty;1]\\cup[4;+\\infty)",
                    "Произведение двух линейных множителей неотрицательно вне промежутка между корнями.");

                sol.AddStep(
                    "Ограничение второго слагаемого",
                    null,
                    "2x-6>0\\implies x>3",
                    "Степень с отрицательным иррациональным показателем требует строго положительного основания.");

                sol.AddStep(
                    "Пересечение условий",
                    null,
                    "((-\\infty;1]\\cup[4;+\\infty))\\cap(3;+\\infty)=[4;+\\infty)",
                    "Оставим значения, удовлетворяющие обоим ограничениям.");
            }
            else
            {
                sol.AddStep(
                    "Область определения первого слагаемого",
                    null,
                    "x^2-5x+4=(x-1)(x-4)\\ge0",
                    "Для степени с положительным дробным показателем и чётным знаменателем основание должно быть неотрицательным.");

                sol.AddStep(
                    "Решение неравенства",
                    null,
                    "x\\in(-\\infty;1]\\cup[4;+\\infty)",
                    "Решим квадратное неравенство методом интервалов.");

                sol.AddStep(
                    "Ограничения второго слагаемого",
                    null,
                    "\\frac{16-x^2}{x+3}\\ne0,\\quad x+3\\ne0",
                    "Отрицательная степень запрещает нулевое основание; знаменатель дроби также не должен равняться нулю.");

                sol.AddStep(
                    "Исключение недопустимых значений",
                    null,
                    "x\\ne-4,\\quad x\\ne-3,\\quad x\\ne4",
                    "Числитель 16-x² обращается в ноль при x=−4 и x=4, а знаменатель — при x=−3.");

                sol.AddStep(
                    "Итоговая область определения",
                    null,
                    answer,
                    "Объединим ограничения и исключим недопустимые точки из исходного множества.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        public static StructuredSolution BuildPyramidSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о пирамиде",
                Difficulty = difficulty
            };

            if (tid == "pyramid-volume-via-apothem")
            {
                int a = Convert.ToInt32(p["a"]);
                int l = Convert.ToInt32(p["l"]);
                int h = Convert.ToInt32(p["h"]);

                int baseArea = a * a;

                sol.AddStep(
                    "Радиус вписанной окружности основания",
                    null,
                    $"r=\\frac{{a}}{{2}}=\\frac{{{a}}}{{2}}={a / 2}",
                    "В основании правильной четырёхугольной пирамиды лежит квадрат.");

                sol.AddStep(
                    "Высота пирамиды",
                    null,
                    $"h=\\sqrt{{l^2-r^2}}=\\sqrt{{{l}^2-({a / 2})^2}}={h}",
                    "Апофема, высота пирамиды и радиус вписанной окружности образуют прямоугольный треугольник.");

                sol.AddStep(
                    "Площадь основания",
                    null,
                    $"S_{{осн}}=a^2={a}^2={baseArea}",
                    "Площадь квадратного основания равна квадрату его стороны.");

                sol.AddStep(
                    "Вычисление объёма",
                    null,
                    $"V=\\frac{{1}}{{3}}S_{{осн}}h=\\frac{{1}}{{3}}\\cdot{baseArea}\\cdot{h}={answer}",
                    "Объём пирамиды равен одной трети произведения площади основания на высоту.");
            }
            else if (tid == "pyramid-lateral-surface-regular")
            {
                int a = Convert.ToInt32(p["a"]);
                int l = Convert.ToInt32(p["l"]);
                int perimeter = 4 * a;

                sol.AddStep(
                    "Периметр основания",
                    null,
                    $"P_{{осн}}=4a=4\\cdot{a}={perimeter}",
                    "Основание правильной четырёхугольной пирамиды — квадрат.");

                sol.AddStep(
                    "Формула боковой поверхности",
                    null,
                    "S_{бок}=\\frac{1}{2}P_{осн}l",
                    "Площадь боковой поверхности правильной пирамиды равна половине произведения периметра основания на апофему.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"S_{{бок}}=\\frac{{1}}{{2}}\\cdot{perimeter}\\cdot{l}={answer}",
                    "Подставим периметр основания и длину апофемы.");
            }
            else
            {
                int baseArea = Convert.ToInt32(p["baseArea"]);
                int h = Convert.ToInt32(p["h"]);

                sol.AddStep(
                    "Исходные данные",
                    null,
                    $"S_{{осн}}={baseArea},\\quad h={h}",
                    "Запишем площадь основания и высоту пирамиды.");

                sol.AddStep(
                    "Формула объёма",
                    null,
                    "V=\\frac{1}{3}S_{осн}h",
                    "Объём пирамиды равен одной трети произведения площади основания на высоту.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"V=\\frac{{1}}{{3}}\\cdot{baseArea}\\cdot{h}={answer}",
                    "Подставим значения и вычислим объём.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        public static StructuredSolution BuildConeSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о конусе",
                Difficulty = difficulty
            };

            if (tid == "cone-total-surface")
            {
                int r = Convert.ToInt32(p["r"]);
                int l = Convert.ToInt32(p["l"]);

                sol.AddStep(
                    "Формула полной поверхности",
                    null,
                    "S_{полн}=\\pi r^2+\\pi rl=\\pi r(r+l)",
                    "Полная поверхность конуса состоит из основания и боковой поверхности.");

                sol.AddStep(
                    "Подстановка радиуса и образующей",
                    null,
                    $"\\frac{{S}}{{\\pi}}=r(r+l)={r}({r}+{l})",
                    "Разделим формулу площади на π, как требует условие.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"\\frac{{S}}{{\\pi}}={answer}",
                    "Выполним арифметические действия.");
            }
            else if (tid == "cone-lateral-surface-pyth")
            {
                int r = Convert.ToInt32(p["r"]);
                int h = Convert.ToInt32(p["h"]);
                int l = Convert.ToInt32(p["l"]);

                sol.AddStep(
                    "Нахождение образующей",
                    null,
                    $"l=\\sqrt{{r^2+h^2}}=\\sqrt{{{r}^2+{h}^2}}={l}",
                    "Радиус, высота и образующая конуса образуют прямоугольный треугольник.");

                sol.AddStep(
                    "Формула боковой поверхности",
                    null,
                    "S_{бок}=\\pi rl",
                    "Площадь боковой поверхности конуса равна произведению π, радиуса и образующей.");

                sol.AddStep(
                    "Подстановка и вычисление",
                    null,
                    $"\\frac{{S_{{бок}}}}{{\\pi}}={r}\\cdot{l}={answer}",
                    "Подставим найденную образующую и разделим площадь на π.");
            }
            else
            {
                int r = Convert.ToInt32(p["r"]);
                int h = Convert.ToInt32(p["h"]);

                sol.AddStep(
                    "Формула объёма конуса",
                    null,
                    "V=\\frac{1}{3}\\pi r^2h",
                    "Объём конуса составляет одну треть произведения площади основания на высоту.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"\\frac{{V}}{{\\pi}}=\\frac{{1}}{{3}}\\cdot{r}^2\\cdot{h}",
                    "Разделим формулу на π и подставим радиус и высоту.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"\\frac{{V}}{{\\pi}}={answer}",
                    "Выполним арифметические действия.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        public static StructuredSolution BuildSphereBallSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о сфере или шаре",
                Difficulty = difficulty
            };

            if (tid == "sphere-plane-section-area")
            {
                int R = Convert.ToInt32(p["R"]);
                int dist = Convert.ToInt32(p["dist"]);
                int rSection = Convert.ToInt32(p["rSection"]);

                sol.AddStep(
                    "Связь радиусов и расстояния",
                    null,
                    "r^2+d^2=R^2",
                    "Радиус сечения, расстояние от центра до плоскости и радиус шара образуют прямоугольный треугольник.");

                sol.AddStep(
                    "Радиус кругового сечения",
                    null,
                    $"r=\\sqrt{{R^2-d^2}}=\\sqrt{{{R}^2-{dist}^2}}={rSection}",
                    "Применим теорему Пифагора.");

                sol.AddStep(
                    "Площадь сечения",
                    null,
                    $"S=\\pi r^2=\\pi\\cdot{rSection}^2={rSection * rSection}\\pi",
                    "Площадь кругового сечения равна π, умноженному на квадрат его радиуса.");

                sol.AddStep(
                    "Ответ в требуемом формате",
                    null,
                    $"\\frac{{S}}{{\\pi}}={answer}",
                    "По условию требуется указать площадь, делённую на π.");
            }
            else if (tid == "sphere-ball-volume-exact")
            {
                int R = Convert.ToInt32(p["R"]);

                sol.AddStep(
                    "Формула объёма шара",
                    null,
                    "V=\\frac{4}{3}\\pi R^3",
                    "Объём шара равен четырём третьим произведения π на куб радиуса.");

                sol.AddStep(
                    "Подстановка радиуса",
                    null,
                    $"\\frac{{V}}{{\\pi}}=\\frac{{4}}{{3}}\\cdot{R}^3",
                    "Разделим формулу на π и подставим радиус.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"\\frac{{V}}{{\\pi}}={answer}",
                    "Выполним возведение в куб и умножение.");
            }
            else
            {
                int R = Convert.ToInt32(p["R"]);

                sol.AddStep(
                    "Формула площади поверхности сферы",
                    null,
                    "S=4\\pi R^2",
                    "Площадь поверхности сферы равна четырём произведениям π на квадрат радиуса.");

                sol.AddStep(
                    "Подстановка радиуса",
                    null,
                    $"\\frac{{S}}{{\\pi}}=4\\cdot{R}^2",
                    "Разделим формулу площади на π.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"\\frac{{S}}{{\\pi}}={answer}",
                    "Вычислим квадрат радиуса и умножим результат на четыре.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        public static StructuredSolution BuildRegularPolyhedraSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string tid = Convert.ToString(p["templateId"]);
            string answer = Convert.ToString(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = tid,
                MethodName = "Решение задачи о правильном многограннике",
                Difficulty = difficulty
            };

            if (tid == "regular-polyhedra-tetrahedron-surface")
            {
                int a = Convert.ToInt32(p["a"]);

                sol.AddStep(
                    "Площадь одной грани",
                    null,
                    "S_1=\\frac{a^2\\sqrt{3}}{4}",
                    "Каждая грань правильного тетраэдра является равносторонним треугольником.");

                sol.AddStep(
                    "Площадь четырёх граней",
                    null,
                    $"S=4\\cdot\\frac{{{a}^2\\sqrt{{3}}}}{{4}}={a * a}\\sqrt{{3}}",
                    "Умножим площадь одной грани на четыре.");

                sol.AddStep(
                    "Запись требуемого значения",
                    null,
                    $"\\frac{{S}}{{\\sqrt{{3}}}}={answer}",
                    "Сократим выражение на √3 согласно формату ответа.");
            }
            else if (tid == "regular-polyhedra-euler-dodecahedron")
            {
                int vertices = Convert.ToInt32(p["vertices"]);
                int faces = Convert.ToInt32(p["faces"]);

                sol.AddStep(
                    "Формула Эйлера",
                    null,
                    "V-E+F=2",
                    "Для выпуклого многогранника число вершин минус число рёбер плюс число граней равно двум.");

                sol.AddStep(
                    "Подстановка",
                    null,
                    $"{vertices}-E+{faces}=2",
                    "Подставим количество вершин и граней додекаэдра.");

                sol.AddStep(
                    "Нахождение числа рёбер",
                    null,
                    $"E={vertices}+{faces}-2={answer}",
                    "Выразим количество рёбер из формулы Эйлера.");
            }
            else
            {
                sol.AddStep(
                    "Свойство куба",
                    null,
                    "У куба 6 квадратных граней, 8 вершин и 12 рёбер.",
                    "Куб является правильным гексаэдром.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Число рёбер куба фиксировано и не зависит от длины его ребра.");
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static void Register(ISolutionBuilder builder)
        {
            if (builder == null || string.IsNullOrWhiteSpace(builder.SupportedTemplateId)) return;
            _builders[builder.SupportedTemplateId.Trim()] = builder;
        }

        public static void Register(string templateId, Func<Dictionary<string, object>, string, StructuredSolution> builder)
        {
            if (string.IsNullOrWhiteSpace(templateId) || builder == null) return;
            _functionBuilders[templateId.Trim()] = builder;
        }

        public static bool Supports(string templateId)
        {
            if (string.IsNullOrWhiteSpace(templateId)) return false;
            string tid = templateId.Trim();
            return _builders.ContainsKey(tid) || _functionBuilders.ContainsKey(tid);
        }

        public static StructuredSolution Build(string templateId, Dictionary<string, object> parameters, string difficulty = "Средний")
        {
            if (string.IsNullOrWhiteSpace(templateId)) return null;
            string tid = templateId.Trim();

            if (_builders.TryGetValue(tid, out var builder))
                return builder.Build(parameters ?? new Dictionary<string, object>(), difficulty);

            if (_functionBuilders.TryGetValue(tid, out var fn))
                return fn(parameters ?? new Dictionary<string, object>(), difficulty);

            return null;
        }

        private static string GetStructuredParam(
            Dictionary<string, object> parameters,
            string key,
            string fallback = "")
        {
            if (parameters != null &&
                parameters.TryGetValue(key, out var value) &&
                value != null)
            {
                return value.ToString();
            }

            return fallback;
        }

        private static int GetStructuredInt(
            Dictionary<string, object> parameters,
            string key,
            int fallback = 0)
        {
            if (parameters != null &&
                parameters.TryGetValue(key, out var value) &&
                value != null)
            {
                return Convert.ToInt32(value);
            }

            return fallback;
        }

        private static StructuredSolution CreateTemplateSolution(
            string templateId,
            string methodName,
            string difficulty,
            string answer)
        {
            return new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = methodName,
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };
        }

        // ============================================================
        // 70. ЧИСЛОВЫЕ ПРОМЕЖУТКИ
        // ============================================================

        private static StructuredSolution BuildIntervalsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Работа с числовыми промежутками",
                difficulty,
                answer);

            if (templateId == "intervals-from-inequality")
            {
                int left = GetStructuredInt(p, "left");
                int right = GetStructuredInt(p, "right");

                sol.AddStep(
                    "Исходное двойное неравенство",
                    null,
                    $"{left} \\le x \\le {right}",
                    "Обе границы включены в множество решений, поскольку используются знаки нестрогого неравенства.");

                sol.AddStep(
                    "Переход к числовому промежутку",
                    null,
                    $"x \\in [{left}; {right}]",
                    "Левая и правая границы включаются в отрезок.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Запишем множество решений в виде числового промежутка.");

                return sol;
            }

            if (templateId == "intervals-intersection")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int d = GetStructuredInt(p, "d");

                sol.AddStep(
                    "Запись заданных промежутков",
                    null,
                    $"[{a}; {b}) \\quad\\text{{и}}\\quad [{c}; {d}]",
                    "В первом промежутке левая граница включена, а правая исключена. Во втором обе границы включены.");

                sol.AddStep(
                    "Определение общей части",
                    null,
                    $"[{a}; {b}) \\cap [{c}; {d}] = [{c}; {b})",
                    "Левая граница пересечения равна большей из левых границ, а правая — меньшей из правых границ.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "В пересечение входят числа от левой границы включительно до правой границы исключительно.");

                return sol;
            }

            if (templateId == "intervals-count-integers")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int d = GetStructuredInt(p, "d");
                int count = GetStructuredInt(p, "count");

                sol.AddStep(
                    "Нахождение пересечения",
                    null,
                    $"[{a}; {b}) \\cap [{c}; {d}] = [{c}; {b})",
                    "Определим общую часть промежутков по их границам.");

                sol.AddStep(
                    "Определение целых чисел",
                    null,
                    $"c \\le n < b",
                    $"Целые числа начинаются с {c} и заканчиваются числом {b - 1}, поскольку граница b не входит в промежуток.");

                sol.AddStep(
                    "Подсчёт количества",
                    null,
                    $"{b} - {c} = {count}",
                    "Для целых чисел от c до b − 1 включительно количество равно b − c.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получили количество целых чисел, принадлежащих пересечению.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 71. СТЕПЕНИ С ЦЕЛЫМ ПОКАЗАТЕЛЕМ
        // ============================================================

        private static StructuredSolution BuildIntegerPowersSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Преобразование степеней",
                difficulty,
                answer);

            if (templateId == "integer-powers-standard-form")
            {
                int number = GetStructuredInt(p, "number");
                int coefficient = GetStructuredInt(p, "coefficient");
                int exponent = GetStructuredInt(p, "exponent");

                sol.AddStep(
                    "Выделение степени десяти",
                    null,
                    $"{number} = {coefficient} \\cdot 10^{exponent}",
                    "Представим число как произведение коэффициента и целой степени десяти.");

                sol.AddStep(
                    "Запись в стандартном виде",
                    null,
                    answer,
                    "Стандартная форма имеет вид a · 10ⁿ, где коэффициент a находится от 1 до 10.");

                return sol;
            }

            if (templateId == "integer-powers-fraction-negative")
            {
                int numerator = GetStructuredInt(p, "numerator", 1);
                int denominator = GetStructuredInt(p, "denominator");
                int power = GetStructuredInt(p, "power");

                sol.AddStep(
                    "Правило отрицательной степени",
                    null,
                    $"\\left(\\frac{{{numerator}}}{{{denominator}}}\\right)^{{-{power}}} = " +
                    $"\\left(\\frac{{{denominator}}}{{{numerator}}}\\right)^{{{power}}}",
                    "При переходе к положительному показателю переворачиваем дробь.");

                sol.AddStep(
                    "Вычисление степени",
                    null,
                    $"{denominator}^{power} = {answer}",
                    "Возводим обратную дробь в положительную степень. В данном шаблоне числитель исходной дроби равен единице.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем полученное значение.");

                return sol;
            }

            if (templateId == "integer-powers-negative-product")
            {
                int p1 = GetStructuredInt(p, "p1");
                int p2 = GetStructuredInt(p, "p2");

                sol.AddStep(
                    "Правило умножения степеней",
                    null,
                    $"2^{{-{p2}}} \\cdot 2^{{{p1 + p2}}} = " +
                    $"2^{{-{p2} + ({p1 + p2})}}",
                    "При умножении степеней с одинаковым основанием показатели складываются.");

                sol.AddStep(
                    "Упрощение показателя",
                    null,
                    $"-{p2} + ({p1 + p2}) = {p1}",
                    "Складываем показатели и сокращаем противоположные слагаемые.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"2^{p1} = {answer}",
                    "Вычисляем полученную целую степень двойки.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 72. СИСТЕМЫ НЕЛИНЕЙНЫХ УРАВНЕНИЙ
        // ============================================================

        private static StructuredSolution BuildNonlinearSystemSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение системы нелинейных уравнений",
                difficulty,
                answer);

            if (templateId == "nonlinear-system-parabola-line")
            {
                int k = GetStructuredInt(p, "k");

                sol.AddStep(
                    "Приравнивание выражений для y",
                    null,
                    $"x^2 = {k}x",
                    "В обеих строках системы задано значение одной и той же переменной y, поэтому правые части равны.");

                sol.AddStep(
                    "Разложение на множители",
                    null,
                    $"x^2 - {k}x = 0 \\implies x(x - {k}) = 0",
                    "Переносим все слагаемые в одну часть и выносим x за скобки.");

                sol.AddStep(
                    "Нахождение значений x",
                    null,
                    $"x_1 = 0, \\quad x_2 = {k}",
                    "Произведение равно нулю, если хотя бы один из множителей равен нулю.");

                sol.AddStep(
                    "Нахождение соответствующих y",
                    null,
                    $"y_1 = 0^2 = 0, \\quad y_2 = {k}^2 = {k * k}",
                    "Подставляем найденные значения x в уравнение y = x².");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем обе пары решений системы.");

                return sol;
            }

            if (templateId == "nonlinear-system-vieta")
            {
                int x1 = GetStructuredInt(p, "x1");
                int x2 = GetStructuredInt(p, "x2");
                int sum = GetStructuredInt(p, "sum");
                int product = GetStructuredInt(p, "product");

                sol.AddStep(
                    "Переход к квадратному уравнению",
                    null,
                    $"t^2 - {sum}t + {product} = 0",
                    "По теореме Виета числа x и y являются корнями уравнения, сумма корней которого равна заданной сумме, а произведение — заданному произведению.");

                sol.AddStep(
                    "Нахождение корней",
                    null,
                    $"t_1 = {x1}, \\quad t_2 = {x2}",
                    $"Сумма корней равна {x1 + x2}, а произведение равно {x1 * x2}.");

                sol.AddStep(
                    "Возврат к переменным x и y",
                    null,
                    $"(x; y) = ({x1}; {x2}) \\quad\\text{{или}}\\quad ({x2}; {x1})",
                    "Корни можно распределить между x и y в обоих порядках, поскольку условия системы симметричны.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем все упорядоченные пары решений.");

                return sol;
            }

            if (templateId == "nonlinear-system-circle-line")
            {
                int x1 = GetStructuredInt(p, "x1");
                int x2 = GetStructuredInt(p, "x2");
                int sum = GetStructuredInt(p, "sum");
                int product = GetStructuredInt(p, "product");
                int sumSquares = GetStructuredInt(p, "sumSquares");

                sol.AddStep(
                    "Выражение одной переменной",
                    null,
                    $"y = {sum} - x",
                    "Из уравнения x + y = S выразим y через x.");

                sol.AddStep(
                    "Подстановка в первое уравнение",
                    null,
                    $"x^2 + ({sum} - x)^2 = {sumSquares}",
                    "Заменяем y на найденное выражение в уравнении x² + y² = заданное число.");

                sol.AddStep(
                    "Раскрытие скобок и упрощение",
                    null,
                    $"2x^2 - {2 * sum}x + {sum * sum - sumSquares} = 0",
                    $"Раскрываем квадрат разности. Так как S² − сумма квадратов равна 2xy = 2 · {product}, после деления на 2 получаем квадратное уравнение.");

                sol.AddStep(
                    "Решение квадратного уравнения",
                    null,
                    $"x^2 - {sum}x + {product} = 0 " +
                    $"\\implies x_1 = {x1},\\; x_2 = {x2}",
                    $"Сумма корней равна {x1 + x2}, произведение равно {x1 * x2}. Этим условиям удовлетворяют найденные корни.");

                sol.AddStep(
                    "Вычисление y и запись пар",
                    null,
                    $"({x1}; {x2}) \\quad\\text{{и}}\\quad ({x2}; {x1})",
                    "Из равенства x + y = S получаем соответствующие вторые координаты для каждого корня x.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем обе пары решений системы.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 73. ТРИГОНОМЕТРИЯ
        // ============================================================

        private static StructuredSolution BuildTrigBasicSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Вычисление тригонометрических выражений",
                difficulty,
                answer);

            if (templateId == "trig-basic-table-angle")
            {
                string expression = GetStructuredParam(p, "expression");
                string evaluation = GetStructuredParam(p, "evaluation");

                sol.AddStep(
                    "Табличные значения",
                    expression,
                    evaluation,
                    "Используем известные значения синуса и косинуса стандартных углов.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "После подстановки табличных значений выполняем арифметические действия.");

                return sol;
            }

            if (templateId == "trig-basic-reduction-formulas")
            {
                string expression = GetStructuredParam(p, "expression");
                string reduction = GetStructuredParam(p, "reduction");

                sol.AddStep(
                    "Формулы приведения",
                    expression,
                    reduction,
                    "Используем формулы sin(180° − α) = sin α и cos(180° − α) = −cos α.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Вычисляем выражение после приведения углов к табличным значениям.");

                return sol;
            }

            if (templateId == "trig-basic-obtuse-cos-from-sin")
            {
                string sinValue = GetStructuredParam(p, "sin");
                string cosValue = GetStructuredParam(p, "cos");
                int multiplier = GetStructuredInt(p, "multiplier");

                sol.AddStep(
                    "Основное тригонометрическое тождество",
                    null,
                    "\\sin^2\\alpha + \\cos^2\\alpha = 1",
                    "Выразим квадрат косинуса через синус.");

                sol.AddStep(
                    "Нахождение косинуса",
                    null,
                    $"\\cos\\alpha = -\\sqrt{{1 - ({sinValue})^2}} = {cosValue}",
                    "Косинус тупого угла отрицателен, поэтому выбираем отрицательный корень.");

                sol.AddStep(
                    "Вычисление выражения",
                    null,
                    $"{multiplier}\\cos\\alpha = {multiplier}\\cdot({cosValue}) = {answer}",
                    "Подставляем найденное значение косинуса и умножаем на заданный коэффициент.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем окончательный результат.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 74. ИССЛЕДОВАНИЕ ФУНКЦИИ С ПОМОЩЬЮ ПРОИЗВОДНОЙ
        // ============================================================

        private static StructuredSolution BuildFuncAnalysisSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Исследование функции с помощью производной",
                difficulty,
                answer);

            if (templateId == "func-analysis-critical-point")
            {
                int b = GetStructuredInt(p, "b");

                sol.AddStep(
                    "Нахождение производной",
                    null,
                    $"y' = 2x - {b}",
                    "Производная x² равна 2x, производная линейного слагаемого −bx равна −b, производная константы равна нулю.");

                sol.AddStep(
                    "Условие критической точки",
                    null,
                    $"2x - {b} = 0",
                    "Для поиска критических точек приравниваем производную к нулю.");

                sol.AddStep(
                    "Решение уравнения",
                    null,
                    $"x = \\frac{{{b}}}{{2}} = {answer}",
                    "Переносим b в правую часть и делим обе части на 2.");

                return sol;
            }

            int r = GetStructuredInt(p, "r");
            int coefficient = GetStructuredInt(p, "coefficient");

            sol.AddStep(
                "Нахождение производной",
                null,
                $"y' = 3x^2 - {coefficient} = 3(x^2 - {r * r})",
                "Используем правило дифференцирования степенной функции: производная x³ равна 3x², а производная −3r²x равна −3r².");

            sol.AddStep(
                "Нахождение критических точек",
                null,
                $"3(x^2 - {r * r}) = 0 " +
                $"\\implies x^2 = {r * r} " +
                $"\\implies x_1 = -{r},\\; x_2 = {r}",
                "Разлагаем разность квадратов и находим значения, при которых производная равна нулю.");

            if (templateId == "func-analysis-find-max")
            {
                sol.AddStep(
                    "Определение точки максимума",
                    null,
                    $"x = -{r}",
                    "При переходе через x = −r производная меняет знак с положительного на отрицательный. Следовательно, функция сначала возрастает, затем убывает, и здесь находится локальный максимум.");
            }
            else if (templateId == "func-analysis-find-min")
            {
                sol.AddStep(
                    "Определение точки минимума",
                    null,
                    $"x = {r}",
                    "При переходе через x = r производная меняет знак с отрицательного на положительный. Следовательно, функция сначала убывает, затем возрастает, и здесь находится локальный минимум.");
            }

            sol.AddStep(
                "Ответ",
                null,
                answer,
                "Записываем абсциссу найденной точки экстремума.");

            return sol;
        }

        // ============================================================
        // 75. ЛОГАРИФМИЧЕСКАЯ ФУНКЦИЯ
        // ============================================================

        private static StructuredSolution BuildLogFunctionSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Нахождение области определения логарифмической функции",
                difficulty,
                answer);

            if (templateId == "log-func-domain-simple")
            {
                int c = GetStructuredInt(p, "cBase");

                sol.AddStep(
                    "Условие существования логарифма",
                    null,
                    $"x - {c} > 0",
                    "Аргумент логарифма должен быть строго положительным.");

                sol.AddStep(
                    "Решение неравенства",
                    null,
                    $"x > {c}",
                    $"Переносим число {c} в правую часть.");

                sol.AddStep(
                    "Запись области определения",
                    null,
                    answer,
                    "Граница не включается, потому что при x = c аргумент логарифма равен нулю.");

                return sol;
            }

            if (templateId == "log-func-domain-linear")
            {
                int b = GetStructuredInt(p, "b");
                int k = GetStructuredInt(p, "k");
                int bound = GetStructuredInt(p, "bound");

                sol.AddStep(
                    "Условие существования логарифма",
                    null,
                    $"{b} - {k}x > 0",
                    "Аргумент логарифма должен быть строго положительным.");

                sol.AddStep(
                    "Перенос слагаемого",
                    null,
                    $"{k}x < {b}",
                    "Переносим слагаемое с x и меняем знак неравенства при умножении на −1.");

                sol.AddStep(
                    "Деление на положительный коэффициент",
                    null,
                    $"x < \\frac{{{b}}}{{{k}}} = {bound}",
                    "Делим обе части на положительное число, поэтому знак неравенства не меняется.");

                sol.AddStep(
                    "Запись области определения",
                    null,
                    answer,
                    "Все допустимые значения x лежат левее найденной границы.");

                return sol;
            }

            if (templateId == "log-func-domain-quadratic")
            {
                int r1 = GetStructuredInt(p, "r1");
                int r2 = GetStructuredInt(p, "r2");
                int sum = GetStructuredInt(p, "S");
                int product = GetStructuredInt(p, "P");

                sol.AddStep(
                    "Условие существования логарифма",
                    null,
                    $"x^2 - {sum}x + {product} > 0",
                    "Аргумент логарифма должен быть строго положительным.");

                sol.AddStep(
                    "Разложение квадратного трёхчлена",
                    null,
                    $"(x - {r1})(x - {r2}) > 0",
                    $"Корни квадратного трёхчлена: {r1} и {r2}.");

                sol.AddStep(
                    "Решение квадратного неравенства",
                    null,
                    $"x < {r1} \\quad \\text{{или}} \\quad x > {r2}",
                    "Ветви параболы направлены вверх. Выражение положительно вне промежутка между корнями.");

                sol.AddStep(
                    "Область определения",
                    null,
                    answer,
                    "Корни не включаются, поскольку аргумент логарифма не может равняться нулю.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 76. ТЕЛА ВРАЩЕНИЯ
        // ============================================================

        private static StructuredSolution BuildRevolutionBodiesSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение задачи на тела вращения",
                difficulty,
                answer);

            if (templateId == "revolution-cylinder-axis-section")
            {
                int squareArea = GetStructuredInt(p, "sSquare");
                int diameter = GetStructuredInt(p, "sideBase");
                int radius = GetStructuredInt(p, "rBase");

                sol.AddStep(
                    "Определение формы сечения",
                    null,
                    "S = a^2",
                    "Осевое сечение цилиндра — прямоугольник, стороны которого равны высоте цилиндра и диаметру основания. По условию этот прямоугольник является квадратом.");

                sol.AddStep(
                    "Нахождение стороны квадрата",
                    null,
                    $"a = \\sqrt{{{squareArea}}} = {diameter}",
                    "Извлекаем квадратный корень из площади квадрата.");

                sol.AddStep(
                    "Переход от диаметра к радиусу",
                    null,
                    $"R = \\frac{{{diameter}}}{{2}} = {radius}",
                    "Радиус основания равен половине диаметра.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем радиус основания цилиндра.");

                return sol;
            }

            if (templateId == "revolution-cone-generatrix")
            {
                int radius = GetStructuredInt(p, "R");
                int height = GetStructuredInt(p, "H");
                int generatrix = GetStructuredInt(p, "L");

                int radicand = radius * radius + height * height;

                sol.AddStep(
                    "Выбор формулы",
                    null,
                    "l^2 = r^2 + h^2",
                    "Радиус основания, высота и образующая конуса образуют прямоугольный треугольник.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"l = \\sqrt{{{radius}^2 + {height}^2}} = \\sqrt{{{radicand}}}",
                    "По теореме Пифагора вычисляем квадрат образующей.");

                sol.AddStep(
                    "Вычисление образующей",
                    null,
                    $"l = {generatrix}",
                    "Извлекаем квадратный корень из полученного значения.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем длину образующей.");

                return sol;
            }

            if (templateId == "revolution-cylinder-parallel-section")
            {
                int radius = GetStructuredInt(p, "R");
                int distance = GetStructuredInt(p, "Dist");
                int halfChord = GetStructuredInt(p, "HalfChord");
                int height = GetStructuredInt(p, "H");
                int chord = GetStructuredInt(p, "chord");
                int area = GetStructuredInt(p, "area");

                int radicand = radius * radius - distance * distance;

                sol.AddStep(
                    "Определение формы сечения",
                    null,
                    "S = h \\cdot a",
                    "Сечение цилиндра плоскостью, параллельной его оси, представляет собой прямоугольник.");

                sol.AddStep(
                    "Нахождение половины хорды",
                    null,
                    $"x = \\sqrt{{R^2 - d^2}} = " +
                    $"\\sqrt{{{radius}^2 - {distance}^2}} = " +
                    $"\\sqrt{{{radicand}}} = {halfChord}",
                    "Радиус, расстояние от оси до плоскости и половина хорды образуют прямоугольный треугольник.");

                sol.AddStep(
                    "Нахождение ширины сечения",
                    null,
                    $"a = 2x = 2 \\cdot {halfChord} = {chord}",
                    "Ширина сечения равна всей длине хорды основания.");

                sol.AddStep(
                    "Вычисление площади",
                    null,
                    $"S = {chord} \\cdot {height} = {area}",
                    "Площадь прямоугольника равна произведению его сторон.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем площадь сечения.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 77. ЗАДАЧИ НА СУММУ И РАЗНОСТЬ
        // ============================================================

        private static StructuredSolution BuildSumDiffPartsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение текстовой задачи на части, сумму и разность",
                difficulty,
                answer);

            if (templateId == "word-parts-sum-diff-direct")
            {
                int sum = GetStructuredInt(p, "sumVal");
                int difference = GetStructuredInt(p, "delta");
                int secondBox = GetStructuredInt(p, "secondBox");
                int adjustedSum = sum - difference;

                sol.AddStep(
                    "Устранение разности",
                    null,
                    $"{sum} - {difference} = {adjustedSum}",
                    "Если убрать из общей суммы разницу между двумя количествами, останется удвоенное меньшее количество.");

                sol.AddStep(
                    "Нахождение меньшего количества",
                    null,
                    $"{adjustedSum} : 2 = {secondBox}",
                    "Делим оставшееся количество поровну между двумя равными частями.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получили количество яблок во второй корзине.");

                return sol;
            }

            if (templateId == "word-parts-multiple-times")
            {
                int multiplier = GetStructuredInt(p, "k");
                int part = GetStructuredInt(p, "part");
                int total = GetStructuredInt(p, "total");
                int bigger = GetStructuredInt(p, "bigger");

                sol.AddStep(
                    "Определение количества частей",
                    null,
                    $"1 + {multiplier} = {multiplier + 1}",
                    "Меньший рулон соответствует одной части, а больший — заданному количеству таких частей.");

                sol.AddStep(
                    "Нахождение одной части",
                    null,
                    $"{total} : {multiplier + 1} = {part}",
                    "Делим общую длину ткани на общее число частей.");

                sol.AddStep(
                    "Нахождение большего количества",
                    null,
                    $"{part} \\cdot {multiplier} = {bigger}",
                    "Умножаем длину одной части на число частей в первом рулоне.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем длину ткани в первом рулоне.");

                return sol;
            }

            if (templateId == "word-parts-transfer-equal")
            {
                int total = GetStructuredInt(p, "total");
                int transfer = GetStructuredInt(p, "transfer");
                int finalEach = GetStructuredInt(p, "finalEach");
                int inFirst = GetStructuredInt(p, "inFirst");

                sol.AddStep(
                    "Нахождение количества после перекладывания",
                    null,
                    $"{total} : 2 = {finalEach}",
                    "После перекладывания количество чая в двух ящиках стало одинаковым, поэтому общую массу делим на два.");

                sol.AddStep(
                    "Восстановление первоначального количества",
                    null,
                    $"{finalEach} + {transfer} = {inFirst}",
                    "Из первого ящика переложили указанную массу во второй. Значит, первоначально в первом ящике было на эту массу больше, чем осталось после перекладывания.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем первоначальное количество чая в первом ящике.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 78. ФОРМУЛЫ ДВИЖЕНИЯ
        // ============================================================

        private static StructuredSolution BuildMotionFormulasSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение задачи на движение",
                difficulty,
                answer);

            if (templateId == "motion-single-object-direct")
            {
                int distance = GetStructuredInt(p, "dist");
                int time = GetStructuredInt(p, "time");
                int speed = GetStructuredInt(p, "speed");

                sol.AddStep(
                    "Выбор формулы",
                    null,
                    "v = \\frac{S}{t}",
                    "При равномерном движении скорость равна расстоянию, делённому на время.");

                sol.AddStep(
                    "Подстановка данных",
                    null,
                    $"v = \\frac{{{distance}}}{{{time}}} = {speed}",
                    "Подставляем известные расстояние и время.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем скорость поезда.");

                return sol;
            }

            if (templateId == "motion-towards-each-other")
            {
                int v1 = GetStructuredInt(p, "v1");
                int v2 = GetStructuredInt(p, "v2");
                int time = GetStructuredInt(p, "t");
                int sumSpeed = v1 + v2;
                int distance = GetStructuredInt(p, "sTotal");

                sol.AddStep(
                    "Нахождение скорости сближения",
                    null,
                    $"v_{{\\text{{сбл}}}} = {v1} + {v2} = {sumSpeed}",
                    "При движении навстречу друг другу скорости складываются.");

                sol.AddStep(
                    "Вычисление расстояния",
                    null,
                    $"S = {sumSpeed} \\cdot {time} = {distance}",
                    "Расстояние между городами равно скорости сближения, умноженной на время до встречи.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние между городами.");

                return sol;
            }

            if (templateId == "motion-river-upstream")
            {
                int boatSpeed = GetStructuredInt(p, "vBoat");
                int riverSpeed = GetStructuredInt(p, "vRiver");
                int time = GetStructuredInt(p, "t");
                int upstreamSpeed = GetStructuredInt(p, "vUp");
                int distance = GetStructuredInt(p, "sUp");

                sol.AddStep(
                    "Нахождение скорости против течения",
                    null,
                    $"v_{{\\text{{пр}}}} = {boatSpeed} - {riverSpeed} = {upstreamSpeed}",
                    "При движении против течения скорость катера уменьшается на скорость течения.");

                sol.AddStep(
                    "Нахождение пройденного расстояния",
                    null,
                    $"S = {upstreamSpeed} \\cdot {time} = {distance}",
                    "Расстояние равно скорости движения, умноженной на время.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние, пройденное катером.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 79. ДЕСЯТИЧНЫЕ ДРОБИ
        // ============================================================

        private static StructuredSolution BuildDecOpsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Вычисления с десятичными дробями",
                difficulty,
                answer);

            if (templateId == "dec-ops-add-simple")
            {
                string d1 = GetStructuredParam(p, "d1");
                string d2 = GetStructuredParam(p, "d2");

                sol.AddStep(
                    "Запись суммы",
                    null,
                    $"{d1} + {d2}",
                    "Запишем слагаемые так, чтобы соответствующие разряды десятичных дробей были расположены друг под другом.");

                sol.AddStep(
                    "Сложение десятичных дробей",
                    null,
                    $"{d1} + {d2} = {answer}",
                    "Складываем целые части и соответствующие дробные разряды.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем полученную сумму.");

                return sol;
            }

            if (templateId == "dec-ops-brackets-two-step")
            {
                string a = GetStructuredParam(p, "a");
                string b = GetStructuredParam(p, "b");
                string c = GetStructuredParam(p, "c");
                string inner = GetStructuredParam(p, "inner");

                sol.AddStep(
                    "Вычисление выражения в скобках",
                    null,
                    $"{b} - {c} = {inner}",
                    "Сначала выполняем действие в скобках согласно порядку арифметических действий.");

                sol.AddStep(
                    "Вычитание результата из первого числа",
                    null,
                    $"{a} - {inner} = {answer}",
                    "Вычитаем из первого числа результат вычислений в скобках.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем итог вычисления.");

                return sol;
            }

            if (templateId == "dec-ops-sub-from-integer")
            {
                int whole = GetStructuredInt(p, "whole");
                string subValue = GetStructuredParam(p, "subVal");
                string subValueAligned = GetStructuredParam(p, "subValAligned");

                sol.AddStep(
                    "Выравнивание десятичных разрядов",
                    null,
                    $"{whole}.000 - {subValueAligned}",
                    "Представим целое число в тысячных долях, чтобы удобно выполнять вычитание.");

                sol.AddStep(
                    "Вычитание десятичных дробей",
                    null,
                    $"{whole}.000 - {subValueAligned} = {answer}",
                    $"Вычитаем {subValue} из целого числа, учитывая разряды десятичной дроби.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем вычисленную разность.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 80. ДЕЛЕНИЕ С ОСТАТКОМ
        // ============================================================

        private static StructuredSolution BuildDivRemainderSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Деление с остатком",
                difficulty,
                answer);

            if (templateId == "div-rem-find-dividend")
            {
                int divisor = GetStructuredInt(p, "b");
                int quotient = GetStructuredInt(p, "qVal");
                int remainder = GetStructuredInt(p, "r");
                int dividend = GetStructuredInt(p, "dividend");

                sol.AddStep(
                    "Формула деления с остатком",
                    null,
                    $"a = b \\cdot q + r",
                    "Делимое равно произведению делителя и неполного частного плюс остаток.");

                sol.AddStep(
                    "Подстановка известных значений",
                    null,
                    $"a = {divisor} \\cdot {quotient} + {remainder}",
                    "Подставляем делитель, неполное частное и остаток.");

                sol.AddStep(
                    "Вычисление делимого",
                    null,
                    $"a = {divisor * quotient} + {remainder} = {dividend}",
                    $"Остаток {remainder} меньше делителя {divisor}, поэтому полученная запись соответствует делению с остатком.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем найденное делимое.");

                return sol;
            }

            if (templateId == "div-rem-floor-lookup")
            {
                int perFloor = GetStructuredInt(p, "perFloor");
                int floor = GetStructuredInt(p, "floor");
                int apartment = GetStructuredInt(p, "apartment");
                int completedFloors = floor - 1;
                int remainder = apartment - completedFloors * perFloor;

                sol.AddStep(
                    "Определение числа квартир на пройденных этажах",
                    null,
                    $"({floor} - 1) \\cdot {perFloor} = {completedFloors * perFloor}",
                    "До нужного этажа расположены floor − 1 полностью пройденных этажей.");

                sol.AddStep(
                    "Представление номера квартиры",
                    null,
                    $"{apartment} = {perFloor} \\cdot {completedFloors} + {remainder}",
                    "Делим номер квартиры на количество квартир на этаже. Остаток показывает её положение внутри этажа.");

                sol.AddStep(
                    "Определение этажа",
                    null,
                    $"\\left\\lfloor\\frac{{{apartment}-1}}{{{perFloor}}}\\right\\rfloor+1 = {floor}",
                    "Номер этажа равен целой части от деления apartment − 1 на количество квартир на этаже плюс один.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем номер этажа.");

                return sol;
            }

            if (templateId == "div-rem-ceil-transport")
            {
                int capacity = GetStructuredInt(p, "capacity");
                int fullBuses = GetStructuredInt(p, "fullBuses");
                int remPeople = GetStructuredInt(p, "remPeople");
                int totalPeople = GetStructuredInt(p, "totalPeople");
                int busesNeeded = GetStructuredInt(p, "busesNeeded");

                sol.AddStep(
                    "Деление общего числа пассажиров",
                    null,
                    $"{totalPeople} = {capacity} \\cdot {fullBuses} + {remPeople}",
                    "Определяем количество полностью заполненных автобусов и число пассажиров, которым ещё не хватило места.");

                sol.AddStep(
                    "Проверка остатка",
                    null,
                    $"0 < {remPeople} < {capacity}",
                    "Остаток положительный, но меньше вместимости одного автобуса. Значит, понадобится ещё один автобус.");

                sol.AddStep(
                    "Подсчёт автобусов",
                    null,
                    $"{fullBuses} + 1 = {busesNeeded}",
                    "Добавляем один автобус для оставшихся пассажиров.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем минимальное количество автобусов.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 81. ПРИЗНАКИ ДЕЛИМОСТИ
        // ============================================================

        private static StructuredSolution BuildDivisibilitySolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Применение признаков делимости",
                difficulty,
                answer);

            if (templateId == "divisibility-by-nine")
            {
                int d1 = GetStructuredInt(p, "d1");
                int d2 = GetStructuredInt(p, "d2");
                int d3 = GetStructuredInt(p, "d3");
                int curSum = GetStructuredInt(p, "curSum");
                int star = GetStructuredInt(p, "star");
                int finalSum = curSum + star;

                sol.AddStep(
                    "Признак делимости на 9",
                    null,
                    $"S = {d1} + {d2} + {d3} + x",
                    "Число делится на 9 тогда и только тогда, когда сумма его цифр делится на 9.");

                sol.AddStep(
                    "Сумма известных цифр",
                    null,
                    $"{d1} + {d2} + {d3} = {curSum}",
                    "Сначала складываем все цифры, кроме неизвестной.");

                sol.AddStep(
                    "Подбор неизвестной цифры",
                    null,
                    $"{curSum} + {star} = {finalSum}",
                    $"При цифре {star} сумма цифр равна {finalSum}, которое делится на 9 без остатка.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем цифру, которую нужно поставить вместо звёздочки.");

                return sol;
            }

            if (templateId == "divisibility-by-four")
            {
                int prefix = GetStructuredInt(p, "prefix");
                int tenDigit = GetStructuredInt(p, "tenDigit");
                int unitDigit = GetStructuredInt(p, "unitDigit");
                int lastTwo = tenDigit * 10 + unitDigit;

                sol.AddStep(
                    "Признак делимости на 4",
                    null,
                    $"\\text{{Число }} {lastTwo} = 10\\cdot {tenDigit}+{unitDigit}",
                    "На делимость целого числа на 4 влияют только две его последние цифры.");

                sol.AddStep(
                    "Проверка последних двух цифр",
                    null,
                    $"{lastTwo} : 4 = {lastTwo / 4}",
                    $"Число {lastTwo} делится на 4 без остатка, следовательно, и всё исходное число делится на 4.");

                sol.AddStep(
                    "Выбор цифры",
                    null,
                    $"x = {unitDigit}",
                    "Выбираем наименьшую цифру, при которой число из двух последних цифр делится на 4.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    $"Цифра вместо звёздочки в числе, начинающемся с {prefix}, равна {unitDigit}.");

                return sol;
            }

            if (templateId == "divisibility-combined-2-3-5")
            {
                int thousands = GetStructuredInt(p, "thousands");
                int hundreds = GetStructuredInt(p, "hundreds");
                int tens = GetStructuredInt(p, "tens");
                int ansDigit = GetStructuredInt(p, "ansDigit");
                int knownSum = thousands + hundreds + tens;
                int finalSum = knownSum + ansDigit;

                sol.AddStep(
                    "Признаки делимости",
                    null,
                    "\\text{Число оканчивается цифрой }0",
                    "Число с последней цифрой 0 делится на 2 и на 5. Для выполнения условия о делимости на 3 используем сумму цифр.");

                sol.AddStep(
                    "Сумма известных цифр",
                    null,
                    $"{thousands} + {hundreds} + {tens} + 0 = {knownSum}",
                    "Складываем все известные цифры числа.");

                sol.AddStep(
                    "Условие делимости на 3",
                    null,
                    $"{knownSum} + x = {finalSum}",
                    "Подбираем наименьшую цифру x от 0 до 9, при которой сумма цифр кратна 3. Для данного генератора искомая цифра равна 0, 1 или 2.");

                sol.AddStep(
                    "Проверка",
                    null,
                    $"{finalSum} : 3 = {finalSum / 3}",
                    "Сумма цифр делится на 3 без остатка, значит, исходное число делится на 3.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем найденную цифру.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 82. НОД И НОК
        // ============================================================

        private static StructuredSolution BuildGcdLcmSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Нахождение НОД и НОК",
                difficulty,
                answer);

            if (templateId == "gcd-two-numbers")
            {
                int n1 = GetStructuredInt(p, "n1");
                int n2 = GetStructuredInt(p, "n2");
                int gcd = GetStructuredInt(p, "gcdBase");
                int m1 = GetStructuredInt(p, "m1");
                int m2 = GetStructuredInt(p, "m2");

                sol.AddStep(
                    "Разложение чисел на множители",
                    null,
                    $"{n1} = {gcd} \\cdot {m1}, \\qquad {n2} = {gcd} \\cdot {m2}",
                    "Представляем оба числа как произведение общего множителя и оставшихся множителей.");

                sol.AddStep(
                    "Определение общего делителя",
                    null,
                    $"{m1}\\text{{ и }}{m2}\\text{{ взаимно просты}}",
                    "Оставшиеся множители из наборов генератора взаимно просты, поэтому дополнительного общего множителя нет.");

                sol.AddStep(
                    "Нахождение НОД",
                    null,
                    $"\\operatorname{{НОД}}({n1};{n2}) = {gcd}",
                    "Наибольший общий делитель равен общему множителю.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем НОД чисел.");

                return sol;
            }

            if (templateId == "lcm-two-composite-numbers")
            {
                int g = GetStructuredInt(p, "g");
                int u = GetStructuredInt(p, "u");
                int v = GetStructuredInt(p, "v");
                int aNum = GetStructuredInt(p, "aNum");
                int bNum = GetStructuredInt(p, "bNum");
                int lcm = GetStructuredInt(p, "lcmVal");

                sol.AddStep(
                    "Разложение чисел",
                    null,
                    $"{aNum} = {g}\\cdot {u}, \\qquad {bNum} = {g}\\cdot {v}",
                    "Записываем оба числа через их общий множитель.");

                sol.AddStep(
                    "Формула НОК",
                    null,
                    $"\\operatorname{{НОК}}(a;b)=\\frac{{a\\cdot b}}{{\\operatorname{{НОД}}(a;b)}}",
                    "НОК двух чисел можно найти как их произведение, делённое на НОД.");

                sol.AddStep(
                    "Вычисление НОК",
                    null,
                    $"\\operatorname{{НОК}}({aNum};{bNum}) = {g}\\cdot {u}\\cdot {v} = {lcm}",
                    "В данном генераторе множители u и v взаимно просты, поэтому их произведение с g равно НОК.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем наименьшее общее кратное.");

                return sol;
            }

            if (templateId == "lcm-periodic-schedule")
            {
                int t1 = GetStructuredInt(p, "t1");
                int t2 = GetStructuredInt(p, "t2");
                int gcd = GetStructuredInt(p, "gcd");
                int lcm = GetStructuredInt(p, "lcm");

                sol.AddStep(
                    "Поиск общего интервала",
                    null,
                    $"\\operatorname{{НОК}}({t1};{t2})",
                    "Чтобы найти момент следующего одновременного отправления, нужно найти наименьшее общее кратное интервалов.");

                sol.AddStep(
                    "Использование НОД",
                    null,
                    $"\\operatorname{{НОД}}({t1};{t2}) = {gcd}",
                    "Находим наибольший общий делитель двух интервалов.");

                sol.AddStep(
                    "Вычисление НОК",
                    null,
                    $"\\operatorname{{НОК}}({t1};{t2}) = \\frac{{{t1}\\cdot {t2}}}{{{gcd}}} = {lcm}",
                    "Делим произведение интервалов на их НОД.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Автобусы снова отправятся вместе через найденное количество минут.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 83. УРАВНЕНИЯ И ВЫРАЖЕНИЯ С ПЕРЕМЕННЫМИ
        // ============================================================

        private static StructuredSolution BuildMath05EquationSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение уравнения",
                difficulty,
                answer);

            if (templateId == "eq-single-step-addition")
            {
                int aVal = GetStructuredInt(p, "aVal");
                int sum = GetStructuredInt(p, "sum");
                int xBase = GetStructuredInt(p, "xBase");

                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    $"{aVal} + x = {sum}",
                    "Нужно найти неизвестное слагаемое.");

                sol.AddStep(
                    "Перенос известного слагаемого",
                    null,
                    $"x = {sum} - {aVal}",
                    "Чтобы найти неизвестное слагаемое, вычитаем известное слагаемое из суммы.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"x = {sum - aVal} = {xBase}",
                    "Выполняем вычитание.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем корень уравнения.");

                return sol;
            }

            if (templateId == "eq-bracket-multiplier")
            {
                int k = GetStructuredInt(p, "k");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int x0 = GetStructuredInt(p, "x0");

                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    $"{k}(x - {b}) = {c}",
                    "Чтобы найти x, сначала избавимся от множителя перед скобками.");

                sol.AddStep(
                    "Деление обеих частей на коэффициент",
                    null,
                    $"x - {b} = \\frac{{{c}}}{{{k}}} = {c / k}",
                    "Делим обе части уравнения на k.");

                sol.AddStep(
                    "Нахождение неизвестного",
                    null,
                    $"x = {c / k} + {b} = {x0}",
                    "Прибавляем b к обеим частям уравнения.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем корень уравнения.");

                return sol;
            }

            if (templateId == "eq-nested-bracket-three-step")
            {
                int x0 = GetStructuredInt(p, "x0");
                int div = GetStructuredInt(p, "div");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int A = GetStructuredInt(p, "A");
                int R = GetStructuredInt(p, "R");

                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    $"{A} - \\left(\\frac{{{b}}}{{x}} + {c}\\right) = {R}",
                    "Начинаем с уравнения, в котором неизвестное находится в знаменателе дроби внутри скобок.");

                sol.AddStep(
                    "Перенос выражения со скобками",
                    null,
                    $"\\frac{{{b}}}{{x}} + {c} = {A} - {R} = {A - R}",
                    "Вычитаем правую часть из A и учитываем знак выражения в скобках.");

                sol.AddStep(
                    "Выделение дроби",
                    null,
                    $"\\frac{{{b}}}{{x}} = {A - R} - {c} = {div}",
                    "Вычитаем c из обеих частей уравнения.");

                sol.AddStep(
                    "Нахождение x",
                    null,
                    $"x = \\frac{{{b}}}{{{div}}} = {x0}",
                    "Из равенства b/x = div получаем x = b/div. Найденное значение не равно нулю, поэтому оно допустимо.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем корень уравнения.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 84. ОБЫКНОВЕННЫЕ ДРОБИ
        // ============================================================

        private static StructuredSolution BuildFractionsBasicSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Действия с обыкновенными дробями",
                difficulty,
                answer);

            if (templateId == "fract-same-denom-add")
            {
                int n1 = GetStructuredInt(p, "n1");
                int n2 = GetStructuredInt(p, "n2");
                int denominator = GetStructuredInt(p, "denB");
                int sumN = GetStructuredInt(p, "sumN");

                sol.AddStep(
                    "Правило сложения дробей",
                    null,
                    $"\\frac{{{n1}}}{{{denominator}}} + \\frac{{{n2}}}{{{denominator}}}",
                    "У дробей одинаковые знаменатели, поэтому складываем числители, а знаменатель оставляем прежним.");

                sol.AddStep(
                    "Сложение числителей",
                    null,
                    $"\\frac{{{n1}+{n2}}}{{{denominator}}} = \\frac{{{sumN}}}{{{denominator}}}",
                    "Выполняем сложение числителей.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем сумму в виде обыкновенной дроби.");

                return sol;
            }

            if (templateId == "fract-sub-from-whole")
            {
                int whole = GetStructuredInt(p, "whole");
                int numerator = GetStructuredInt(p, "num");
                int denominator = GetStructuredInt(p, "den");
                int remainingNumerator = denominator - numerator;
                int wholePart = whole - 1;

                sol.AddStep(
                    "Представление целого числа",
                    null,
                    $"{whole} = {wholePart} + 1 = {wholePart} + \\frac{{{denominator}}}{{{denominator}}}",
                    "Выделяем одну единицу из целого числа и представляем её дробью со знаменателем, равным знаменателю вычитаемой дроби.");

                sol.AddStep(
                    "Вычитание дробей",
                    null,
                    $"\\frac{{{denominator}}}{{{denominator}}} - \\frac{{{numerator}}}{{{denominator}}} = \\frac{{{remainingNumerator}}}{{{denominator}}}",
                    "При одинаковых знаменателях вычитаем числители.");

                sol.AddStep(
                    "Сборка смешанного числа",
                    null,
                    $"{wholePart} + \\frac{{{remainingNumerator}}}{{{denominator}}} = {answer}",
                    "Прибавляем оставшуюся дробную часть к целой части.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем результат в виде смешанного числа.");

                return sol;
            }

            if (templateId == "fract-part-of-remainder-story")
            {
                int total = GetStructuredInt(p, "Total");
                int d1 = GetStructuredInt(p, "D1");
                int d2 = GetStructuredInt(p, "D2");
                int day1 = GetStructuredInt(p, "day1");
                int rest1 = GetStructuredInt(p, "rest1");
                int day2 = GetStructuredInt(p, "day2");
                int remaining = GetStructuredInt(p, "remaining");

                sol.AddStep(
                    "Количество страниц за первый день",
                    null,
                    $"\\frac{{{1}}}{{{d1}}}\\cdot {total} = {day1}",
                    $"Находим {d1}-ю часть от общего количества страниц.");

                sol.AddStep(
                    "Нахождение остатка после первого дня",
                    null,
                    $"{total} - {day1} = {rest1}",
                    "Вычитаем прочитанные страницы из общего количества.");

                sol.AddStep(
                    "Количество страниц за второй день",
                    null,
                    $"\\frac{{{1}}}{{{d2}}}\\cdot {rest1} = {day2}",
                    $"Во второй день ученик прочитал одну {d2}-ю часть от оставшихся страниц.");

                sol.AddStep(
                    "Окончательный остаток",
                    null,
                    $"{rest1} - {day2} = {remaining}",
                    "Из остатка после первого дня вычитаем количество страниц, прочитанных во второй день.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем количество страниц, которое осталось прочитать.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 85. СТЕПЕНИ С НАТУРАЛЬНЫМ ПОКАЗАТЕЛЕМ
        // ============================================================

        private static StructuredSolution BuildNaturalPowersSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Вычисление степенных выражений",
                difficulty,
                answer);

            int a = GetStructuredInt(p, "a");
            int b = GetStructuredInt(p, "b");

            if (templateId == "powers-direct-subtraction")
            {
                int aSquared = a * a;
                int bSquared = b * b;

                sol.AddStep(
                    "Вычисление квадратов",
                    null,
                    $"{a}^2 = {aSquared}, \\qquad {b}^2 = {bSquared}",
                    "Квадрат числа равен произведению этого числа на само себя.");

                sol.AddStep(
                    "Вычитание",
                    null,
                    $"{aSquared} - {bSquared} = {answer}",
                    "Вычитаем квадрат меньшего основания из квадрата большего основания.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение выражения.");

                return sol;
            }

            if (templateId == "powers-multistep")
            {
                int aSquared = a * a;
                int bSquared = b * b;
                int doubled = 2 * aSquared;

                sol.AddStep(
                    "Определение порядка действий",
                    null,
                    $"2\\cdot {a}^2 + {b}^2",
                    "Сначала вычисляем степени, затем умножение и в последнюю очередь сложение.");

                sol.AddStep(
                    "Вычисление степеней",
                    null,
                    $"{a}^2 = {aSquared}, \\qquad {b}^2 = {bSquared}",
                    "Возводим оба числа в квадрат.");

                sol.AddStep(
                    "Умножение и сложение",
                    null,
                    $"2\\cdot {aSquared} + {bSquared} = {doubled} + {bSquared} = {answer}",
                    "Умножаем первый квадрат на 2 и прибавляем второй квадрат.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем полученное число.");

                return sol;
            }

            if (templateId == "powers-difference-cubes")
            {
                int aSquared = a * a;
                int ab = a * b;
                int bSquared = b * b;

                sol.AddStep(
                    "Формула разности кубов",
                    null,
                    "\\frac{a^3-b^3}{a-b}=a^2+ab+b^2",
                    "Используем формулу разности кубов. Она применима, поскольку a не равно b.");

                sol.AddStep(
                    "Подстановка числовых значений",
                    null,
                    $"\\frac{{{a}^3-{b}^3}}{{{a}-{b}}} = {aSquared}+{ab}+{bSquared}",
                    "Заменяем выражение по формуле разности кубов, что позволяет избежать отдельного вычисления больших кубов.");

                sol.AddStep(
                    "Вычисление суммы",
                    null,
                    $"{aSquared}+{ab}+{bSquared} = {answer}",
                    "Вычисляем квадраты, произведение и сумму трёх слагаемых.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем результат.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 86. УМНОЖЕНИЕ И ДЕЛЕНИЕ ДЕСЯТИЧНЫХ ДРОБЕЙ
        // ============================================================

        private static StructuredSolution BuildDecimalMultDivSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Умножение и деление десятичных дробей",
                difficulty,
                answer);

            if (templateId == "dec-mult-power-ten")
            {
                string val = GetStructuredParam(p, "val");
                int shift = GetStructuredInt(p, "shift");

                sol.AddStep(
                    "Правило умножения на 10 или 100",
                    null,
                    $"{val}\\cdot {shift}",
                    "При умножении десятичной дроби на 10 запятая сдвигается на один разряд вправо, а при умножении на 100 — на два.");

                sol.AddStep(
                    "Перенос десятичной запятой",
                    null,
                    $"{val}\\cdot {shift} = {answer}",
                    "Сдвигаем запятую вправо на соответствующее число разрядов.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем произведение.");

                return sol;
            }

            if (templateId == "dec-mult-two-decimals")
            {
                string a = GetStructuredParam(p, "a");
                string b = GetStructuredParam(p, "b");
                string integerProduct = GetStructuredParam(p, "integerProduct");
                int decimalPlaces = GetStructuredInt(p, "decimalPlaces");

                sol.AddStep(
                    "Умножение без запятых",
                    null,
                    $"{a}\\cdot {b}",
                    "Временно рассматриваем десятичные дроби как целые числа, сохраняя порядок цифр.");

                sol.AddStep(
                    "Подсчёт дробных разрядов",
                    null,
                    $" {decimalPlaces} ",
                    "В первом и втором множителях вместе учитываем количество цифр после запятой.");

                sol.AddStep(
                    "Восстановление десятичной запятой",
                    null,
                    $"{integerProduct}\\longrightarrow {answer}",
                    "В произведении отделяем справа столько десятичных разрядов, сколько их было в обоих множителях вместе.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем произведение десятичных дробей.");

                return sol;
            }

            if (templateId == "dec-div-by-decimal-shift")
            {
                string dividend = GetStructuredParam(p, "dividend");
                string divisor = GetStructuredParam(p, "divisor");
                string shiftedDividend = GetStructuredParam(p, "shiftedDividend");
                string shiftedDivisor = GetStructuredParam(p, "shiftedDivisor");
                int factor = GetStructuredInt(p, "factor");

                sol.AddStep(
                    "Устранение десятичной запятой в делителе",
                    null,
                    $"{dividend}:{divisor}",
                    "Чтобы делить на десятичную дробь, переносим запятую в делителе вправо до получения целого числа.");

                sol.AddStep(
                    "Умножение обоих чисел на одинаковый множитель",
                    null,
                    $"\\frac{{{dividend}}}{{{divisor}}} = \\frac{{{shiftedDividend}}}{{{shiftedDivisor}}}",
                    $"Умножаем делимое и делитель на {factor}. Значение частного от этого не меняется.");

                sol.AddStep(
                    "Выполнение деления",
                    null,
                    $"{shiftedDividend}:{shiftedDivisor} = {answer}",
                    "Делим полученные числа, у которых делитель является целым.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение частного.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 87. ПРОЦЕНТЫ: БАЗОВЫЕ ПОНЯТИЯ И ВЫЧИСЛЕНИЯ
        // ============================================================

        private static StructuredSolution BuildPercentsBasicSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение задач на проценты",
                difficulty,
                answer);

            if (templateId == "pct-find-whole-by-part")
            {
                int pBase = GetStructuredInt(p, "pBase");
                int partVal = GetStructuredInt(p, "partVal");
                int fullNum = GetStructuredInt(p, "fullNum");

                sol.AddStep(
                    "Формула нахождения целого по его проценту",
                    null,
                    $"x=\\frac{{\\text{{часть}}\\cdot100}}{{\\text{{процент}}}}",
                    "Чтобы найти целое по известной части, делим часть на процент, выраженный долей от единицы, или умножаем её на 100 и делим на процент.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"x=\\frac{{{partVal}\\cdot100}}{{{pBase}}}",
                    "Подставляем известную часть и процент.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"x=\\frac{{{partVal * 100}}}{{{pBase}}}={fullNum}",
                    "Выполняем умножение и деление.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем целое число.");

                return sol;
            }

            if (templateId == "pct-ratio-two-numbers")
            {
                int part = GetStructuredInt(p, "part");
                int total = GetStructuredInt(p, "total");
                int pct = GetStructuredInt(p, "pct");

                sol.AddStep(
                    "Формула нахождения процентного отношения",
                    null,
                    $"p=\\frac{{\\text{{часть}}}}{{\\text{{целое}}}}\\cdot100\\%",
                    "Чтобы узнать, сколько процентов одно число составляет от другого, делим первое число на второе и умножаем на 100%.");

                sol.AddStep(
                    "Подстановка чисел",
                    null,
                    $"p=\\frac{{{part}}}{{{total}}}\\cdot100\\%",
                    "Подставляем часть и целое в формулу.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"p={pct}\\%",
                    "Выполняем деление и умножение на 100.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer + "\\%",
                    "Записываем процентное отношение. В числовом поле ответа результат равен процентному числу без знака процента.");

                return sol;
            }

            if (templateId == "pct-find-from-percentage-of-number")
            {
                int baseN = GetStructuredInt(p, "baseN");
                int p2 = GetStructuredInt(p, "p2");
                int intermediate = GetStructuredInt(p, "intermediate");
                int p1 = GetStructuredInt(p, "p1");

                sol.AddStep(
                    "Нахождение известного процента числа",
                    null,
                    $"\\frac{{{baseN}\\cdot {p2}}}{{100}}={intermediate}",
                    $"Сначала вычисляем {p2}% от числа {baseN}.");

                sol.AddStep(
                    "Запись уравнения",
                    null,
                    $"\\frac{{x\\cdot {p1}}}{{100}}={intermediate}",
                    $"Полученное число составляет {p1}% искомого числа x.");

                sol.AddStep(
                    "Нахождение целого числа",
                    null,
                    $"x=\\frac{{{intermediate}\\cdot100}}{{{p1}}}={answer}",
                    "Умножаем известную часть на 100 и делим на процент.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем искомое число.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 88. ОСНОВНЫЕ ЗАДАЧИ НА ПРОЦЕНТЫ
        // ============================================================

        private static StructuredSolution BuildPercentTasksSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение текстовой задачи на проценты",
                difficulty,
                answer);

            if (templateId == "pct-task-direct-percentage-find")
            {
                int totalItems = GetStructuredInt(p, "totalItems");
                int pVal = GetStructuredInt(p, "pVal");
                int part = GetStructuredInt(p, "part");

                sol.AddStep(
                    "Формула нахождения процента от числа",
                    null,
                    $"A=\\frac{{N\\cdot p}}{{100}}",
                    "Чтобы найти p процентов от числа N, умножаем число на процент и делим на 100.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"A=\\frac{{{totalItems}\\cdot {pVal}}}{{100}}",
                    "Подставляем общее количество деревьев и долю, выраженную в процентах.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"A=\\frac{{{totalItems * pVal}}}{{100}}={part}",
                    "Вычисляем количество деревьев, соответствующих указанному проценту.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем количество деревьев.");

                return sol;
            }

            if (templateId == "pct-task-find-total-by-story-part")
            {
                int totalWorkers = GetStructuredInt(p, "totalWorkers");
                int pct = GetStructuredInt(p, "pct");
                int partCount = GetStructuredInt(p, "partCount");

                sol.AddStep(
                    "Переход от процента к дроби",
                    null,
                    $"\\frac{{{pct}}}{{100}}",
                    "Долю рабочих с высшим разрядом можно представить как процент, делённый на 100.");

                sol.AddStep(
                    "Составление формулы",
                    null,
                    $"N=\\frac{{{partCount}\\cdot100}}{{{pct}}}",
                    "Общее количество рабочих равно известной части, умноженной на 100 и разделённой на процент.");

                sol.AddStep(
                    "Вычисление общего количества",
                    null,
                    $"N=\\frac{{{partCount * 100}}}{{{pct}}}={totalWorkers}",
                    "Выполняем умножение и деление.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем общее количество рабочих в цехе.");

                return sol;
            }

            if (templateId == "pct-task-successive-price-change")
            {
                int initPrice = GetStructuredInt(p, "initPrice");
                int p1 = GetStructuredInt(p, "p1");
                int p2 = GetStructuredInt(p, "p2");
                int afterP1 = GetStructuredInt(p, "afterP1");
                int finalPrice = GetStructuredInt(p, "finalPrice");

                sol.AddStep(
                    "Повышение цены",
                    null,
                    $"{initPrice}+\\frac{{{initPrice}\\cdot {p1}}}{{100}}={afterP1}",
                    $"Сначала увеличиваем исходную цену на {p1}%.");

                sol.AddStep(
                    "Нахождение процента снижения",
                    null,
                    $"\\frac{{{afterP1}\\cdot {p2}}}{{100}}",
                    $"Вычисляем {p2}% от цены после повышения.");

                sol.AddStep(
                    "Вычисление конечной цены",
                    null,
                    $"{afterP1}-\\frac{{{afterP1}\\cdot {p2}}}{{100}}={finalPrice}",
                    "Вычитаем найденную сумму снижения из новой цены. Проценты второго изменения берутся уже от изменённой цены.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем итоговую цену товара.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 89. ПРОПОРЦИИ И ИХ ОСНОВНОЕ СВОЙСТВО
        // ============================================================

        private static StructuredSolution BuildProportionsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение пропорции",
                difficulty,
                answer);

            if (templateId == "prop-direct-integer")
            {
                int aValBase = GetStructuredInt(p, "aValBase");
                int bValBase = GetStructuredInt(p, "bValBase");
                int cVal = GetStructuredInt(p, "cVal");
                int xBase = GetStructuredInt(p, "xBase");

                sol.AddStep(
                    "Запись пропорции",
                    null,
                    $"\\frac{{x}}{{{cVal}}}=\\frac{{{bValBase}}}{{{aValBase}}}",
                    "В пропорции отношение первого и второго членов равно отношению третьего и четвёртого членов.");

                sol.AddStep(
                    "Основное свойство пропорции",
                    null,
                    $"{aValBase}x={bValBase}\\cdot {cVal}",
                    "Произведение крайних членов пропорции равно произведению средних членов.");

                sol.AddStep(
                    "Нахождение неизвестного",
                    null,
                    $"x=\\frac{{{bValBase}\\cdot {cVal}}}{{{aValBase}}}={xBase}",
                    "Умножаем известные члены и делим результат на коэффициент при x.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем неизвестный член пропорции.");

                return sol;
            }

            if (templateId == "prop-decimal-terms")
            {
                int c = GetStructuredInt(p, "c");
                int x = GetStructuredInt(p, "x");

                sol.AddStep(
                    "Преобразование отношения",
                    null,
                    $"\\frac{{1.5}}{{x}}=\\frac{{0.5}}{{{c}}}",
                    "Запишем пропорцию в виде отношения двух дробей.");

                sol.AddStep(
                    "Основное свойство пропорции",
                    null,
                    $"0.5x=1.5\\cdot {c}",
                    "Перемножаем крайние и средние члены пропорции.");

                sol.AddStep(
                    "Вычисление неизвестного",
                    null,
                    $"x=\\frac{{1.5\\cdot {c}}}{{0.5}}=3\\cdot {c}={x}",
                    "Деление на 0,5 равносильно умножению на 2, поэтому результат равен трём значениям c.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем неизвестный член пропорции.");

                return sol;
            }

            if (templateId == "prop-binomial-numerator")
            {
                int d = GetStructuredInt(p, "d");
                int c = GetStructuredInt(p, "c");
                int b = GetStructuredInt(p, "b");
                int aVal = GetStructuredInt(p, "aVal");
                int x0 = GetStructuredInt(p, "x0");

                sol.AddStep(
                    "Исходная пропорция",
                    null,
                    $"\\frac{{x+{aVal}}}{{{b}}}=\\frac{{{c}}}{{{d}}}",
                    "Неизвестное находится в числителе первой дроби.");

                sol.AddStep(
                    "Перекрёстное умножение",
                    null,
                    $"{d}(x+{aVal})={b}\\cdot {c}",
                    "По основному свойству пропорции перемножаем крайние и средние члены.");

                sol.AddStep(
                    "Раскрытие скобок и упрощение",
                    null,
                    $"x+{aVal}=\\frac{{{b * c}}}{{{d}}}={b * c / d}",
                    "Делим обе части на d. Поскольку b = m·d в этом шаблоне, деление даёт целое число.");

                sol.AddStep(
                    "Нахождение x",
                    null,
                    $"x={b * c / d}-{aVal}={x0}",
                    "Вычитаем известное слагаемое из обеих частей уравнения.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем найденный корень.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 90. ПРЯМАЯ И ОБРАТНАЯ ПРОПОРЦИОНАЛЬНОСТЬ
        // ============================================================

        private static StructuredSolution BuildPropDependenceSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение задачи на пропорциональную зависимость",
                difficulty,
                answer);

            if (templateId == "prop-dep-inverse-workers-add")
            {
                int workers = GetStructuredInt(p, "workers");
                int days = GetStructuredInt(p, "days");
                int targetDays = GetStructuredInt(p, "targetDays");
                int totalWork = GetStructuredInt(p, "totalWork");
                int totalWorkersNeeded = GetStructuredInt(p, "totalWorkersNeeded");
                int addWorkers = GetStructuredInt(p, "addWorkers");

                sol.AddStep(
                    "Постоянство объёма работы",
                    null,
                    $"W = {workers}\\cdot {days} = {totalWork}",
                    "Объём работы равен числу рабочих, умноженному на количество дней. Предполагается одинаковая производительность всех рабочих.");

                sol.AddStep(
                    "Нахождение необходимого количества рабочих",
                    null,
                    $"N = \\frac{{{totalWork}}}{{{targetDays}}} = {totalWorkersNeeded}",
                    "Делим общий объём работы в человеко-днях на требуемое количество дней.");

                sol.AddStep(
                    "Нахождение количества дополнительных рабочих",
                    null,
                    $"{totalWorkersNeeded} - {workers} = {addWorkers}",
                    "Из необходимого числа рабочих вычитаем количество рабочих, которые уже есть в бригаде.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем количество рабочих, которых нужно добавить.");

                return sol;
            }

            if (templateId == "prop-dep-inverse-speed-time")
            {
                int v1 = GetStructuredInt(p, "v1");
                int t1 = GetStructuredInt(p, "t1");
                int v2 = GetStructuredInt(p, "v2");
                int distance = GetStructuredInt(p, "distance");
                int t2 = GetStructuredInt(p, "t2");

                sol.AddStep(
                    "Нахождение расстояния",
                    null,
                    $"S = {v1}\\cdot {t1} = {distance}",
                    "Сначала находим расстояние по исходным скорости и времени.");

                sol.AddStep(
                    "Нахождение нового времени",
                    null,
                    $"t = \\frac{{{distance}}}{{{v2}}} = {t2}",
                    "При неизменном расстоянии время равно расстоянию, делённому на новую скорость.");

                sol.AddStep(
                    "Проверка обратной зависимости",
                    null,
                    $"{v1}\\cdot {t1} = {v2}\\cdot {t2} = {distance}",
                    "При неизменном пути произведение скорости на время остаётся постоянным.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем время движения с новой скоростью.");

                return sol;
            }

            if (templateId == "prop-dep-direct-recipe")
            {
                int weight1 = GetStructuredInt(p, "weight1");
                int salt1 = GetStructuredInt(p, "salt1");
                int weight2 = GetStructuredInt(p, "weight2");
                int ansSalt = GetStructuredInt(p, "ansSalt");

                sol.AddStep(
                    "Определение зависимости",
                    null,
                    $"\\frac{{{salt1}}}{{{weight1}}}",
                    "Количество соли на каждый килограмм овощей одинаково, поэтому количество соли прямо пропорционально массе овощей.");

                sol.AddStep(
                    "Составление пропорции",
                    null,
                    $"\\frac{{{salt1}}}{{{weight1}}} = \\frac{{x}}{{{weight2}}}",
                    "Обозначаем через x требуемую массу соли и приравниваем отношения соли к массе овощей.");

                sol.AddStep(
                    "Нахождение неизвестного",
                    null,
                    $"x = \\frac{{{salt1}\\cdot {weight2}}}{{{weight1}}} = {ansSalt}",
                    "Умножаем известную массу соли на новую массу овощей и делим на исходную массу овощей.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем требуемую массу соли в граммах.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 91. ОКРУЖНОСТЬ И КРУГ
        // ============================================================

        private static StructuredSolution BuildMath06CircleGeometrySolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Вычисление длины окружности и площади круга",
                difficulty,
                answer);

            if (templateId == "circle-ring-area")
            {
                int r = GetStructuredInt(p, "r");
                int w = GetStructuredInt(p, "w");
                int R = GetStructuredInt(p, "R");
                int diffSquares = GetStructuredInt(p, "diffSquares");
                string area = GetStructuredParam(p, "area");

                sol.AddStep(
                    "Нахождение внешнего радиуса",
                    null,
                    $"R = {r} + {w} = {R}",
                    "Внешний радиус равен радиусу клумбы плюс ширина дорожки.");

                sol.AddStep(
                    "Формула площади кольца",
                    null,
                    "S = \\pi(R^2-r^2)",
                    "Площадь дорожки равна площади большого круга минус площадь клумбы.");

                sol.AddStep(
                    "Подстановка и вычисление",
                    null,
                    $"S \\approx 3{','}14\\cdot({R}^2-{r}^2)" +
                    $" = 3{','}14\\cdot {diffSquares} \\approx {area}",
                    "Подставляем радиусы и используем приближение π ≈ 3,14.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем площадь дорожки в квадратных метрах.");

                return sol;
            }

            if (templateId == "circle-wheel-revolutions")
            {
                int d = GetStructuredInt(p, "d");
                string distance = GetStructuredParam(p, "distance");
                string circumference = GetStructuredParam(p, "circumference");
                int revs = GetStructuredInt(p, "revs");

                sol.AddStep(
                    "Нахождение длины окружности колеса",
                    null,
                    $"C \\approx 3{','}14\\cdot {d} = {circumference}",
                    "За один полный оборот колесо проходит расстояние, равное длине его окружности.");

                sol.AddStep(
                    "Нахождение числа оборотов",
                    null,
                    $"N = \\frac{{{distance}}}{{{circumference}}} = {revs}",
                    "Делим весь путь на расстояние, которое колесо проходит за один оборот.");

                sol.AddStep(
                    "Проверка результата",
                    null,
                    $"{circumference}\\cdot {revs} = {distance}",
                    "Умножение длины окружности на число оборотов даёт пройденную дистанцию.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем количество полных оборотов.");

                return sol;
            }

            if (templateId == "circle-direct-area")
            {
                int radius = GetStructuredInt(p, "radius");
                int radiusSquared = GetStructuredInt(p, "radiusSquared");
                string area = GetStructuredParam(p, "area");

                sol.AddStep(
                    "Формула площади круга",
                    null,
                    "S = \\pi r^2",
                    "Площадь круга равна π, умноженному на квадрат радиуса.");

                sol.AddStep(
                    "Возведение радиуса в квадрат",
                    null,
                    $"{radius}^2 = {radiusSquared}",
                    "Вычисляем квадрат заданного радиуса.");

                sol.AddStep(
                    "Подстановка приближения π",
                    null,
                    $"S \\approx 3{','}14\\cdot {radiusSquared} = {area}",
                    "Вычисляем площадь при условии π ≈ 3,14.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем площадь круга в квадратных сантиметрах.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 92. УРАВНЕНИЯ СО СКОБКАМИ
        // ============================================================

        private static StructuredSolution BuildMath06EquationBracketsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение уравнений со скобками",
                difficulty,
                answer);

            if (templateId == "eq-brackets-two-groups-minus")
            {
                int x0 = GetStructuredInt(p, "x0");
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int d = GetStructuredInt(p, "d");
                int R = GetStructuredInt(p, "R");

                sol.AddStep(
                    "Раскрытие скобок",
                    null,
                    $"{a}x - {a * b} - {c}x - {c * d} = {R}",
                    "Умножаем каждый член первой скобки на a, второй скобки на c. Перед второй скобкой стоит минус, поэтому знаки обоих её членов меняются.");

                sol.AddStep(
                    "Приведение подобных слагаемых",
                    null,
                    $"{a - c}x - {a * b + c * d} = {R}",
                    "Объединяем слагаемые с x и отдельно складываем постоянные слагаемые.");

                sol.AddStep(
                    "Перенос постоянных слагаемых",
                    null,
                    $"({a - c})x = {R + a * b + c * d}",
                    "Переносим постоянные слагаемые в правую часть, меняя их знаки.");

                sol.AddStep(
                    "Деление на коэффициент при x",
                    null,
                    $"x = \\frac{{{R + a * b + c * d}}}{{{a - c}}} = {x0}",
                    "Делим обе части уравнения на коэффициент при неизвестной.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем найденный корень.");

                return sol;
            }

            if (templateId == "eq-brackets-single-expand-transfer")
            {
                int x0 = GetStructuredInt(p, "x0");
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                string cTerm = GetStructuredParam(p, "cTerm");

                sol.AddStep(
                    "Раскрытие скобок",
                    null,
                    $"{a}x - {a * b} = x {cTerm}",
                    "Умножаем каждый член скобки на a.");

                sol.AddStep(
                    "Перенос неизвестных в левую часть",
                    null,
                    $"{a}x - x = {a * b} + ({c})",
                    "Переносим x в левую часть, а остальные слагаемые — в правую.");

                sol.AddStep(
                    "Приведение подобных",
                    null,
                    $"({a - 1})x = {a * b + c}",
                    "Вычитаем коэффициенты при x и складываем постоянные слагаемые справа.");

                sol.AddStep(
                    "Нахождение корня",
                    null,
                    $"x = \\frac{{{a * b + c}}}{{{a - 1}}} = {x0}",
                    "Делим обе части уравнения на коэффициент при x.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем найденный корень уравнения.");

                return sol;
            }

            if (templateId == "eq-brackets-single-step-negative")
            {
                int k = GetStructuredInt(p, "k");
                int prod = GetStructuredInt(p, "prod");
                int ansBase = GetStructuredInt(p, "ansBase");

                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    $"{k}x = {prod}",
                    "Неизвестное умножено на отрицательный коэффициент.");

                sol.AddStep(
                    "Деление обеих частей",
                    null,
                    $"x = \\frac{{{prod}}}{{{k}}}",
                    "Чтобы найти x, делим обе части уравнения на коэффициент при неизвестной.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"x = {ansBase}",
                    "Вычисляем частное. При делении двух чисел с одинаковыми знаками результат положителен, а с разными — отрицателен.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем корень уравнения.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 93. РАЦИОНАЛЬНЫЕ ВЫРАЖЕНИЯ
        // ============================================================

        private static StructuredSolution BuildRationalExpressionsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Преобразование рациональных выражений",
                difficulty,
                answer);

            if (templateId == "rational-expressions-four-operations")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x \\ne 3, \\qquad x \\ne -3",
                    "Знаменатели исходного выражения не должны обращаться в ноль.");

                sol.AddStep(
                    "Разложение многочленов на множители",
                    null,
                    "x^2-9=(x-3)(x+3),\\qquad " +
                    "x^2-6x+9=(x-3)^2",
                    "Используем разность квадратов и квадрат разности.");

                sol.AddStep(
                    "Сокращение первого произведения",
                    null,
                    "\\frac{(x-3)(x+3)}{(x-3)^2}\\cdot" +
                    "\\frac{x-3}{x+3}=1",
                    "Сокращаем одинаковые множители. Это допустимо при x ≠ 3 и x ≠ −3.");

                sol.AddStep(
                    "Приведение оставшихся слагаемых",
                    null,
                    $"1+\\frac{{4}}{{x+3}}-\\frac{{2}}{{x+3}}" +
                    "=1+\\frac{2}{x+3}=\\frac{x+5}{x+3}",
                    "Сначала объединяем дроби с одинаковым знаменателем, затем приводим единицу к знаменателю x + 3.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем упрощённое выражение с сохранением ограничений области допустимых значений.");

                return sol;
            }

            if (templateId == "rational-expressions-different-denominators")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x \\ne 1,\\qquad x \\ne -1",
                    "Оба знаменателя должны быть отличны от нуля.");

                sol.AddStep(
                    "Нахождение общего знаменателя",
                    null,
                    "\\frac{1}{x-1}+\\frac{2}{x+1}" +
                    "=\\frac{x+1+2(x-1)}{(x-1)(x+1)}",
                    "Общий знаменатель равен произведению x − 1 и x + 1. Каждый числитель домножаем на недостающий множитель.");

                sol.AddStep(
                    "Раскрытие скобок в числителе",
                    null,
                    "x+1+2(x-1)=x+1+2x-2=3x-1",
                    "Раскрываем скобки и приводим подобные слагаемые.");

                sol.AddStep(
                    "Упрощение знаменателя",
                    null,
                    "(x-1)(x+1)=x^2-1",
                    "Используем формулу разности квадратов.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получаем рациональную дробь, равную исходной при x ≠ ±1.");

                return sol;
            }

            if (templateId == "rational-expressions-basic-cancel")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "a \\ne 0",
                    "Знаменатель 2a не должен равняться нулю.");

                sol.AddStep(
                    "Сокращение числовых коэффициентов",
                    null,
                    "\\frac{4a^2}{2a}=\\frac{4}{2}\\cdot\\frac{a^2}{a}",
                    "Разделяем числовую часть и буквенную часть дроби.");

                sol.AddStep(
                    "Сокращение степеней",
                    null,
                    "\\frac{4}{2}\\cdot\\frac{a^2}{a}=2a",
                    "Делим 4 на 2 и используем правило a²/a = a при a ≠ 0.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем сокращённую дробь.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 94. ДРОБНО-РАЦИОНАЛЬНЫЕ УРАВНЕНИЯ
        // ============================================================

        private static StructuredSolution BuildRationalEquationsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение дробно-рациональных уравнений",
                difficulty,
                answer);

            if (templateId == "rational-equations-substitution")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x^2+2x\\ne 0 \\quad\\Longrightarrow\\quad x\\ne 0,\\;x\\ne -2",
                    "Знаменатель не может быть равен нулю.");

                sol.AddStep(
                    "Замена общего знаменателя",
                    null,
                    "t=x^2+2x,\\qquad \\frac{1}{t}+\\frac{3}{t}=1",
                    "Заменяем повторяющееся выражение в знаменателях одной переменной t.");

                sol.AddStep(
                    "Решение уравнения относительно t",
                    null,
                    "\\frac{4}{t}=1\\quad\\Longrightarrow\\quad t=4",
                    "Складываем дроби с одинаковым знаменателем и находим t.");

                sol.AddStep(
                    "Возврат к переменной x",
                    null,
                    "x^2+2x=4\\quad\\Longrightarrow\\quad x^2+2x-4=0",
                    "Подставляем вместо t исходное выражение и получаем квадратное уравнение.");

                sol.AddStep(
                    "Решение квадратного уравнения",
                    null,
                    "x=\\frac{-2\\pm\\sqrt{4+16}}{2}=-1\\pm\\sqrt{5}",
                    "Вычисляем дискриминант и находим оба корня квадратного уравнения. Оба корня удовлетворяют ОДЗ.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем оба корня уравнения.");

                return sol;
            }

            if (templateId == "rational-equations-quadratic-odz")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x\\ne 1",
                    "Знаменатель исходной дроби не должен равняться нулю.");

                sol.AddStep(
                    "Умножение обеих частей на знаменатель",
                    null,
                    "x^2-3x+2=2(x-1)",
                    "При x ≠ 1 умножение на x − 1 сохраняет равносильность уравнения.");

                sol.AddStep(
                    "Перенос слагаемых",
                    null,
                    "x^2-5x+4=0",
                    "Раскрываем скобки и переносим все слагаемые в левую часть.");

                sol.AddStep(
                    "Разложение на множители",
                    null,
                    "(x-1)(x-4)=0",
                    "Находим корни квадратного уравнения: x = 1 или x = 4.");

                sol.AddStep(
                    "Проверка ОДЗ",
                    null,
                    "x=1\\text{ исключается},\\qquad x=4\\text{ допустим}",
                    "Корень x = 1 запрещён областью допустимых значений. Остаётся x = 4.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем единственный допустимый корень.");

                return sol;
            }

            if (templateId == "rational-equations-zero-fraction")
            {
                sol.AddStep(
                    "Область допустимых значений",
                    null,
                    "x\\ne 3",
                    "Знаменатель x − 3 не должен равняться нулю.");

                sol.AddStep(
                    "Условие равенства дроби нулю",
                    null,
                    "\\frac{x^2-9}{x-3}=0\\quad\\Longrightarrow\\quad x^2-9=0",
                    "Рациональная дробь равна нулю тогда и только тогда, когда её числитель равен нулю, а знаменатель отличен от нуля.");

                sol.AddStep(
                    "Решение разности квадратов",
                    null,
                    "(x-3)(x+3)=0\\quad\\Longrightarrow\\quad x=3\\text{ или }x=-3",
                    "Приравниваем каждый множитель к нулю.");

                sol.AddStep(
                    "Исключение недопустимого корня",
                    null,
                    "x=3\\text{ не подходит},\\qquad x=-3\\text{ подходит}",
                    "Корень x = 3 обращает исходный знаменатель в ноль. Корень x = −3 допустим.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем единственный допустимый корень.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 95. КВАДРАТИЧНАЯ ФУНКЦИЯ
        // ============================================================

        private static StructuredSolution BuildQuadraticFunctionSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Исследование квадратичной функции",
                difficulty,
                answer);

            int a = GetStructuredInt(p, "a");
            int b = GetStructuredInt(p, "b");
            int c = GetStructuredInt(p, "c");
            int x0 = GetStructuredInt(p, "x0");
            int y0 = GetStructuredInt(p, "y0");

            if (templateId == "quad-func-find-zeros")
            {
                int r1 = GetStructuredInt(p, "r1");
                int r2 = GetStructuredInt(p, "r2");

                string quadratic = GetStructuredParam(p, "quadratic");

                sol.AddStep(
                    "Приравниваем функцию к нулю",
                    null,
                    $"{quadratic} = 0",
                    "Нули функции — это значения x, при которых y = 0.");

                sol.AddStep(
                    "Применяем теорему Виета",
                    null,
                    $"x_1 + x_2 = {r1 + r2}, \\qquad x_1x_2 = {r1 * r2}",
                    "Находим два числа, сумма которых равна коэффициенту при x со сменённым знаком, а произведение равно свободному члену.");

                sol.AddStep(
                    "Записываем корни",
                    null,
                    $"x_1 = {r1}, \\qquad x_2 = {r2}",
                    "Проверяем найденные числа подстановкой в уравнение.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем оба нуля функции.");

                return sol;
            }

            if (templateId == "quad-func-vertex")
            {
                sol.AddStep(
                    "Находим абсциссу вершины",
                    null,
                    $"x_0 = -\\frac{{b}}{{2a}} = -\\frac{{{b}}}{{2\\cdot({a})}} = {x0}",
                    "Абсцисса вершины параболы вычисляется по формуле x₀ = −b/(2a).");

                sol.AddStep(
                    "Находим ординату вершины",
                    null,
                    $"y_0 = {a}({x0})^2 + ({b})({x0}) + ({c}) = {y0}",
                    "Подставляем найденную абсциссу вершины в исходную функцию.");

                sol.AddStep(
                    "Записываем координаты",
                    null,
                    $"V = ({x0}; {y0})",
                    "Координаты вершины состоят из абсциссы x₀ и ординаты y₀.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем координаты вершины параболы.");

                return sol;
            }

            if (templateId == "quad-func-extremum")
            {
                string extremum = a > 0 ? "минимума" : "максимума";

                sol.AddStep(
                    "Определяем направление ветвей",
                    null,
                    $"a = {a} {(a > 0 ? "> 0" : "< 0")}",
                    a > 0
                        ? "При положительном старшем коэффициенте ветви параболы направлены вверх, поэтому вершина задаёт минимум."
                        : "При отрицательном старшем коэффициенте ветви параболы направлены вниз, поэтому вершина задаёт максимум.");

                sol.AddStep(
                    "Находим абсциссу вершины",
                    null,
                    $"x_0 = -\\frac{{{b}}}{{2\\cdot({a})}} = {x0}",
                    "Экстремальное значение квадратичной функции достигается в вершине параболы.");

                sol.AddStep(
                    "Вычисляем экстремальное значение",
                    null,
                    $"y_0 = {a}({x0})^2 + ({b})({x0}) + ({c}) = {y0}",
                    $"Подставляем x₀ в функцию и получаем значение {extremum}.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем наименьшее или наибольшее значение функции.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 96. КВАДРАТНЫЕ НЕРАВЕНСТВА
        // ============================================================

        private static StructuredSolution BuildQuadraticInequalitySolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение квадратных неравенств",
                difficulty,
                answer);

            if (templateId == "quad-ineq-incomplete-strict")
            {
                int a = GetStructuredInt(p, "aVal");

                sol.AddStep(
                    "Переносим выражение к виду квадратного неравенства",
                    null,
                    $"x^2 - {a * a} < 0",
                    "Используем разность квадратов, чтобы определить корни соответствующего уравнения.");

                sol.AddStep(
                    "Находим нули",
                    null,
                    $"x^2 = {a * a} \\implies x_1 = -{a},\\quad x_2 = {a}",
                    "Квадрат числа равен заданному положительному числу при двух противоположных значениях x.");

                sol.AddStep(
                    "Определяем знак выражения",
                    null,
                    $"(x-{a})(x+{a}) < 0",
                    "Парабола направлена вверх, поэтому выражение отрицательно между двумя различными корнями.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Концы интервала не входят в ответ, поскольку неравенство строгое.");

                return sol;
            }

            if (templateId == "quad-ineq-interval")
            {
                int x1 = GetStructuredInt(p, "x1");
                int x2 = GetStructuredInt(p, "x2");

                sol.AddStep(
                    "Находим корни квадратного трёхчлена",
                    null,
                    $"x_1 = {x1},\\qquad x_2 = {x2}",
                    "Корни разделяют числовую прямую на интервалы, где знак выражения может меняться.");

                sol.AddStep(
                    "Определяем направление ветвей",
                    null,
                    "a = 1 > 0",
                    "Ветви параболы направлены вверх.");

                string expression = GetStructuredParam(p, "expression");

                sol.AddStep(
                    "Исходное неравенство",
                    null,
                    expression,
                    "Квадратичный трёхчлен с положительным старшим коэффициентом неположителен между двумя различными корнями, включая сами корни.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Оба конца включены, поскольку в неравенстве используется знак ≤.");

                return sol;
            }

            if (templateId == "quad-ineq-negative-leading-coeff")
            {
                int x1 = GetStructuredInt(p, "x1");
                int x2 = GetStructuredInt(p, "x2");
                string expression = GetStructuredParam(p, "expression");

                sol.AddStep(
                    "Определяем корни выражения",
                    null,
                    $"x_1 = {x1},\\qquad x_2 = {x2}",
                    "Находим нули квадратного трёхчлена.");

                sol.AddStep(
                    "Учитываем старший коэффициент",
                    null,
                    expression,
                    "Старший коэффициент отрицателен, поэтому парабола направлена вниз и положительна между корнями.");

                sol.AddStep(
                    "Определяем множество решений",
                    null,
                    $"x \\in ({x1}; {x2})",
                    "При строгом неравенстве корни исключаются из множества решений.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем открытый интервал между корнями.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 97. МЕТОД ИНТЕРВАЛОВ
        // ============================================================

        private static StructuredSolution BuildIntervalMethodSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение неравенства методом интервалов",
                difficulty,
                answer);

            if (templateId == "interval-method-simple-product")
            {
                int a = GetStructuredInt(p, "aVal");
                int b = GetStructuredInt(p, "bVal");
                string factor1 = GetStructuredParam(p, "factor1");
                string factor2 = GetStructuredParam(p, "factor2");

                sol.AddStep(
                    "Находим нули произведения",
                    null,
                    $"x_1 = {a},\\qquad x_2 = {b}",
                    "Произведение обращается в ноль, когда хотя бы один из его множителей равен нулю.");

                sol.AddStep(
                    "Разбиваем числовую прямую",
                    null,
                    $"{factor1}\\cdot {factor2} > 0",
                    "Два различных корня разбивают числовую прямую на три промежутка.");

                sol.AddStep(
                    "Определяем знаки",
                    null,
                    $"x < {a}\\quad\\text{{или}}\\quad x > {b}",
                    "При положительном старшем коэффициенте произведение двух линейных множителей положительно вне промежутка между корнями.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Корни исключаются из ответа, так как неравенство строгое.");

                return sol;
            }

            if (templateId == "interval-method-rational")
            {
                int r1 = GetStructuredInt(p, "r1");
                int r2 = GetStructuredInt(p, "r2");
                int r3 = GetStructuredInt(p, "r3");
                string numerator = GetStructuredParam(p, "numerator");
                string denominator = GetStructuredParam(p, "denominator");

                sol.AddStep(
                    "Находим нули числителя",
                    null,
                    $"x_1 = {r1},\\qquad x_2 = {r2}",
                    "Нули числителя могут входить в ответ, если знаменатель в этих точках не равен нулю.");

                sol.AddStep(
                    "Находим запрещённое значение",
                    null,
                    $"x_3 = {r3}",
                    "Знаменатель обращается в ноль при x = r₃, поэтому это значение исключается из области допустимых значений.");

                sol.AddStep(
                    "Составляем интервалы знакопостоянства",
                    null,
                    $"\\frac{{{numerator}}}{{{denominator}}} \\le 0",
                    "Располагаем критические точки по возрастанию и определяем знак дроби на каждом промежутке.");

                sol.AddStep(
                    "Отбираем подходящие промежутки",
                    null,
                    answer,
                    "Берём интервалы, где выражение неположительно; нули числителя включаем, нуль знаменателя исключаем.");

                return sol;
            }

            if (templateId == "interval-method-even-power")
            {
                int r1 = GetStructuredInt(p, "r1");
                int r2 = GetStructuredInt(p, "r2");
                string expression = GetStructuredParam(p, "expression");

                sol.AddStep(
                    "Определяем знак квадрата",
                    null,
                    $"(x-{r1})^2 \\ge 0",
                    "Квадрат выражения неотрицателен при всех x и равен нулю при x = r₁.");

                sol.AddStep(
                    "Определяем знак оставшегося множителя",
                    null,
                    $"x-{r2} \\le 0 \\implies x \\le {r2}",
                    "Знак произведения определяется линейным множителем, поскольку квадрат неотрицателен.");

                sol.AddStep(
                    "Учитываем нули",
                    null,
                    expression,
                    "Точка x = r₁ также входит в множество решений, так как обращает произведение в ноль.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем множество решений.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 98. ЧИСЛОВЫЕ ПОСЛЕДОВАТЕЛЬНОСТИ И ПРОГРЕССИИ
        // ============================================================

        private static StructuredSolution BuildProgressionsUnifiedSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение задачи на прогрессию",
                difficulty,
                answer);

            if (templateId == "unified-arith-prog-find-term")
            {
                int a1 = GetStructuredInt(p, "a1");
                int d = GetStructuredInt(p, "d");
                int n1 = GetStructuredInt(p, "n1");
                int n2 = GetStructuredInt(p, "n2");
                int an1 = GetStructuredInt(p, "an1");
                int an2 = GetStructuredInt(p, "an2");
                int targetN = GetStructuredInt(p, "targetN");
                int targetVal = GetStructuredInt(p, "targetVal");

                sol.AddStep(
                    "Формула n-го члена",
                    null,
                    "a_n = a_1 + (n-1)d",
                    "Член арифметической прогрессии равен первому члену плюс произведение разности на номер члена минус один.");

                sol.AddStep(
                    "Нахождение разности прогрессии",
                    null,
                    $"d=\\frac{{a_{{{n2}}}-a_{{{n1}}}}}{{{n2}-{n1}}}" +
                    $"=\\frac{{{an2}-({an1})}}{{{n2 - n1}}}={d}",
                    "Вычитаем два известных члена и делим разность на количество шагов между их номерами.");

                sol.AddStep(
                    "Нахождение первого члена",
                    null,
                    $"a_1=a_{{{n1}}}-({n1}-1)d={an1}-({n1 - 1})({d})={a1}",
                    "Выражаем первый член через известный член прогрессии и разность.");

                sol.AddStep(
                    "Нахождение искомого члена",
                    null,
                    $"a_{{{targetN}}}={a1}+({targetN}-1)({d})={targetVal}",
                    "Подставляем первый член, разность и номер искомого члена.");

                return sol;
            }

            if (templateId == "unified-arith-prog-sum-first-n")
            {
                int a1 = GetStructuredInt(p, "a1");
                int d = GetStructuredInt(p, "d");
                int n = GetStructuredInt(p, "n");
                int an = GetStructuredInt(p, "an");
                int sum = GetStructuredInt(p, "sum");

                sol.AddStep(
                    "Находим последний член",
                    null,
                    $"a_n=a_1+(n-1)d={a1}+({n}-1)({d})={an}",
                    "Вычисляем последний член арифметической прогрессии.");

                sol.AddStep(
                    "Формула суммы первых n членов",
                    null,
                    "S_n=\\frac{a_1+a_n}{2}\\cdot n",
                    "Сумма арифметической прогрессии равна среднему арифметическому первого и последнего членов, умноженному на число членов.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"S_{{{n}}}=\\frac{{{a1}+({an})}}{{2}}\\cdot {n}={sum}",
                    "Подставляем первый и последний члены, а затем умножаем на количество членов.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем сумму прогрессии.");

                return sol;
            }

            if (templateId == "unified-geom-prog-infinite-sum")
            {
                int b1 = GetStructuredInt(p, "b1");
                int qNum = GetStructuredInt(p, "qNum");
                int qDen = GetStructuredInt(p, "qDen");
                string qText = GetStructuredParam(p, "qText");
                int sum = GetStructuredInt(p, "sum");

                sol.AddStep(
                    "Проверка условия существования суммы",
                    null,
                    $"|q|=\\left|{qText}\\right|<1",
                    "Бесконечно убывающая геометрическая прогрессия имеет конечную сумму при |q| < 1.");

                sol.AddStep(
                    "Формула суммы",
                    null,
                    "S=\\frac{b_1}{1-q}",
                    "Сумма бесконечно убывающей геометрической прогрессии равна первому члену, делённому на 1 − q.");

                sol.AddStep(
                    "Подстановка знаменателя прогрессии",
                    null,
                    $"S=\\frac{{{b1}}}{{1-({qText})}}" +
                    $"=\\frac{{{b1}\\cdot {qDen}}}{{{qDen}-{qNum}}}",
                    "Преобразуем знаменатель дроби к общему знаменателю.");

                sol.AddStep(
                    "Вычисление суммы",
                    null,
                    $"S=\\frac{{{b1 * qDen}}}{{{qDen - qNum}}}={sum}",
                    "Выполняем умножение и деление.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем сумму бесконечной геометрической прогрессии.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 99. ЗАДАЧИ НА СМЕСИ И СПЛАВЫ
        // ============================================================

        private static StructuredSolution BuildComplexWordProblemsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение задачи на смеси и сплавы",
                difficulty,
                answer);

            if (templateId == "mix-alloy-ratio-parts")
            {
                int mRatio = GetStructuredInt(p, "mRatio");
                int nRatio = GetStructuredInt(p, "nRatio");
                int multVal = GetStructuredInt(p, "multVal");
                int totalAlloy = GetStructuredInt(p, "totalAlloy");
                int copper = GetStructuredInt(p, "copper");

                sol.AddStep(
                    "Определяем общее количество частей",
                    null,
                    $"{mRatio}+{nRatio}={mRatio + nRatio}",
                    "Складываем числа в отношении меди и цинка.");

                sol.AddStep(
                    "Находим массу одной части",
                    null,
                    $"{totalAlloy}:({mRatio + nRatio})={multVal}",
                    "Общую массу сплава делим на количество частей.");

                sol.AddStep(
                    "Находим массу меди",
                    null,
                    $"{mRatio}\\cdot {multVal}={copper}",
                    "Масса меди равна числу частей меди, умноженному на массу одной части.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем массу меди.");

                return sol;
            }

            if (templateId == "mix-alloy-concentration")
            {
                int m1 = GetStructuredInt(p, "m1");
                int p1 = GetStructuredInt(p, "p1");
                int m2 = GetStructuredInt(p, "m2");
                int p2 = GetStructuredInt(p, "p2");
                int totalM = GetStructuredInt(p, "totalM");
                string pure1 = GetStructuredParam(p, "pure1");
                string pure2 = GetStructuredParam(p, "pure2");
                string totalPure = GetStructuredParam(p, "totalPure");
                int result = GetStructuredInt(p, "result");

                sol.AddStep(
                    "Находим массу чистого вещества в первом растворе",
                    null,
                    $"{m1}\\cdot\\frac{{{p1}}}{{100}}={pure1}",
                    "Масса вещества равна массе раствора, умноженной на процентную концентрацию и делённой на 100.");

                sol.AddStep(
                    "Находим массу вещества во втором растворе",
                    null,
                    $"{m2}\\cdot\\frac{{{p2}}}{{100}}={pure2}",
                    "Аналогично вычисляем количество чистого вещества во втором растворе.");

                sol.AddStep(
                    "Складываем массы",
                    null,
                    $"{pure1}+{pure2}={totalPure}",
                    "При смешивании растворов масса чистого вещества складывается.");

                sol.AddStep(
                    "Вычисляем концентрацию смеси",
                    null,
                    $"\\frac{{{totalPure}}}{{{totalM}}}\\cdot100\\%={result}\\%",
                    "Делим общую массу чистого вещества на общую массу смеси и умножаем на 100%.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer + "\\%",
                    "Записываем процентное содержание вещества в смеси.");

                return sol;
            }

            if (templateId == "mix-alloy-dilution-water")
            {
                int initM = GetStructuredInt(p, "initM");
                int pInit = GetStructuredInt(p, "pInit");
                int pTarget = GetStructuredInt(p, "pTarget");
                string sugar = GetStructuredParam(p, "sugar");
                int finalMass = GetStructuredInt(p, "finalMass");
                int waterToAdd = GetStructuredInt(p, "waterToAdd");

                sol.AddStep(
                    "Находим массу сахара",
                    null,
                    $"{initM}\\cdot\\frac{{{pInit}}}{{100}}={sugar}",
                    "При добавлении чистой воды масса сахара не меняется.");

                sol.AddStep(
                    "Находим общую массу нового раствора",
                    null,
                    $"M=\\frac{{{sugar}}}{{{pTarget}/100}}={finalMass}",
                    "Делим неизменную массу сахара на требуемую концентрацию, выраженную долей от единицы.");

                sol.AddStep(
                    "Вычисляем массу воды",
                    null,
                    $"{finalMass}-{initM}={waterToAdd}",
                    "Из общей массы полученного раствора вычитаем исходную массу раствора.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем массу воды, которую необходимо добавить.");

                return sol;
            }

            return sol;
        }

        public static StructuredSolution BuildLinearEquationSolution(Dictionary<string, object> parameters, string difficulty = "Средний")
        {
            var sol = new StructuredSolution
            {
                TemplateId = "linear-eq-standard",
                MethodName = "Решение линейного уравнения",
                Difficulty = difficulty
            };

            string eq = parameters != null && parameters.ContainsKey("eq") ? parameters["eq"].ToString() : "ax + b = c";
            string root = parameters != null && parameters.ContainsKey("root") ? parameters["root"].ToString() : "x";

            sol.AddStep("Исходное уравнение", null, $"${eq}$", "Запишем заданное линейное уравнение с одной переменной.");
            sol.AddStep("Перенос слагаемых", null, "Перенесем слагаемые с неизвестной в левую часть, а числа — в правую со сменой знаков.", "Используем правила тождественных преобразований уравнений.");
            sol.AddStep("Приведение подобных слагаемых", null, "Упростим обе части уравнения.", "Вычислим результирующие коэффициенты.");
            sol.AddStep("Нахождение корня", null, $"$x = {root}$", "Разделим правую часть на коэффициент при неизвестной.");

            sol.FinalAnswerLatex = root;
            sol.FinalAnswerPlain = root;
            return sol;
        }

        public static StructuredSolution BuildLinearSystemSolution(Dictionary<string, object> parameters, string difficulty = "Средний")
        {
            var sol = new StructuredSolution
            {
                TemplateId = "linear-system-standard",
                MethodName = "Решение системы линейных уравнений",
                Difficulty = difficulty
            };

            string system = parameters != null && parameters.ContainsKey("system") ? parameters["system"].ToString() : "\\begin{cases} ... \\end{cases}";
            string answer = parameters != null && parameters.ContainsKey("answer") ? parameters["answer"].ToString() : "(x; y)";

            sol.AddStep("Запись системы", null, $"$\\begin{{cases}} {system} \\end{{cases}}$", "Запишем исходную систему двух линейных уравнений.");
            sol.AddStep("Метод подстановки или сложения", null, "Выразим одну переменную через другую или выполним почленное сложение/вычитание уравнений.", "Исключим одну из переменных для получения уравнения с одной переменной.");
            sol.AddStep("Нахождение значений", null, $"$({answer})$", "Найдем значения обеих переменных и запишем упорядоченную пару.");

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }

        public static StructuredSolution BuildLinearInequalitySolution(Dictionary<string, object> parameters, string difficulty = "Средний")
        {
            var sol = new StructuredSolution
            {
                TemplateId = "lin-ineq-simple",
                MethodName = "Решение линейного неравенства",
                Difficulty = difficulty
            };

            string ineq = parameters != null && parameters.ContainsKey("ineq") ? parameters["ineq"].ToString() : "ax + b > c";
            string interval = parameters != null && parameters.ContainsKey("interval") ? parameters["interval"].ToString() : "(a; +\\infty)";

            sol.AddStep("Исходное неравенство", null, $"${ineq}$", "Запишем заданное линейное неравенство.");
            sol.AddStep("Преобразование неравенства", null, "Выполним перенос слагаемых и приведем подобные.", "Аналогично уравнениям, при переносе меняем знаки.");
            sol.AddStep("Учет знака при делении", null, "Разделим обе части на коэффициент при x.", "Если коэффициент отрицательный, знак неравенства меняется на противоположный.");

            sol.FinalAnswerLatex = interval;
            sol.FinalAnswerPlain = interval;
            return sol;
        }

        private static int GetIntParam(
            Dictionary<string, object> p,
            string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException($"Отсутствует параметр '{key}'.");

            return Convert.ToInt32(p[key]);
        }

        private static StructuredSolution BuildIntervalsCountIntegers(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int c = GetIntParam(p, "c");
            int d = GetIntParam(p, "d");
            int count = GetIntParam(p, "count");

            var s = new StructuredSolution
            {
                TemplateId = "intervals-count-integers",
                MethodName = "Пересечение числовых промежутков и подсчёт целых чисел",
                Difficulty = difficulty,
                FinalAnswerLatex = count.ToString(),
                FinalAnswerPlain = count.ToString()
            };

            s.AddStep(
                "Находим пересечение",
                null,
                $@"[{a};{b})\cap[{c};{d}]=[{c};{b})",
                "Берём общую часть двух промежутков."
            );

            s.AddStep(
                "Определяем целые числа",
                null,
                $@"{c},{c + 1},\ldots,{b - 1}",
                "Правая граница b не входит в полуинтервал."
            );

            s.AddStep(
                "Считаем количество",
                null,
                $@"{b}-{c}={count}",
                "Количество целых чисел равно разности правой и левой границ."
            );

            return s;
        }

        private static StructuredSolution BuildIntervalsIntersection(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int c = GetIntParam(p, "c");
            int d = GetIntParam(p, "d");

            string answer = $"[{c};{b})";

            var s = new StructuredSolution
            {
                TemplateId = "intervals-intersection",
                MethodName = "Нахождение пересечения числовых промежутков",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Сравниваем границы",
                null,
                $@"\max(a,c)={c},\quad \min(b,d)={b}",
                "Для пересечения выбираем большую левую и меньшую правую границу."
            );

            s.AddStep(
                "Записываем пересечение",
                null,
                $@"[{a};{b})\cap[{c};{d}]=[{c};{b})",
                "Получаем общую часть промежутков."
            );

            return s;
        }

        private static StructuredSolution BuildIntervalsFromInequality(
            Dictionary<string, object> p,
            string difficulty)
        {
            int left = GetIntParam(p, "left");
            int right = GetIntParam(p, "right");

            string answer = $"[{left};{right}]";

            var s = new StructuredSolution
            {
                TemplateId = "intervals-from-inequality",
                MethodName = "Запись решения двойного неравенства в виде промежутка",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Читаем двойное неравенство",
                null,
                $@"{left}\leq x\leq {right}",
                "Обе границы входят в множество решений."
            );

            s.AddStep(
                "Переходим к записи промежутка",
                null,
                $@"x\in[{left};{right}]",
                "Из-за нестрогих знаков используются квадратные скобки."
            );

            return s;
        }

        private static StructuredSolution BuildFractionalBiquadBasic(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r = GetIntParam(p, "r");
            int r4 = GetIntParam(p, "r4");
            string answer = $"-{r}; {r}";

            var s = new StructuredSolution
            {
                TemplateId = "fractional-biquad-basic",
                MethodName = "Решение биквадратного уравнения",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Изолируем четвёртую степень",
                null,
                $@"x^4={r4}={r}^4",
                "Переносим постоянный член в правую часть."
            );

            s.AddStep(
                "Извлекаем корень",
                null,
                $@"x=\pm{r}",
                "Получаем два действительных корня."
            );

            return s;
        }

        private static StructuredSolution BuildFractionalBiquadMedium(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r1 = GetIntParam(p, "r1");
            int r2 = GetIntParam(p, "r2");
            int b = GetIntParam(p, "B");
            int c = GetIntParam(p, "C");

            string answer = $"-{r2}; -{r1}; {r1}; {r2}";

            var s = new StructuredSolution
            {
                TemplateId = "fractional-biquad-medium",
                MethodName = "Замена t=x^2 в биквадратном уравнении",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Вводим замену",
                @"t=x^2",
                $@"t=x^2,\quad t\geq0",
                "Сводим биквадратное уравнение к квадратному."
            );

            s.AddStep(
                "Решаем квадратное уравнение",
                null,
                $@"t^2-{b}t+{c}=0,\quad t_1={r1 * r1},\quad t_2={r2 * r2}",
                "По теореме Виета находим допустимые значения t."
            );

            s.AddStep(
                "Возвращаемся к x",
                null,
                $@"x=\pm{r1},\quad x=\pm{r2}",
                "Так как t=x^2, каждому положительному t соответствуют два значения x."
            );

            return s;
        }

        private static StructuredSolution BuildRationalReducibleComposite(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int t1 = GetIntParam(p, "t1");
            int t2 = GetIntParam(p, "t2");
            string answer = p["answer"].ToString();
            string equation = p["equation"].ToString();

            var s = new StructuredSolution
            {
                TemplateId = "rational-reducible-composite-substitution",
                MethodName = "Замена переменной в сложном биквадратном уравнении",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Вводим замену",
                null,
                $@"t=x^2-{k}x",
                "Сложный трёхчлен рассматриваем как новую переменную."
            );

            s.AddStep(
                "Решаем уравнение относительно t",
                null,
                $@"t^2-2t+{t1 * t2 * -1}=0,\quad t_1={t1},\quad t_2={t2}",
                "Получаем два значения новой переменной."
            );

            s.AddStep(
                "Возвращаемся к x",
                null,
                $@"x^2-{k}x={t1}\quad\text{{и}}\quad x^2-{k}x={t2}",
                "Решаем два квадратных уравнения."
            );

            s.AddStep(
                "Записываем корни",
                null,
                equation,
                "Получаем все действительные корни исходного уравнения."
            );

            return s;
        }

        private static StructuredSolution BuildBiquadraticBasic(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r = GetIntParam(p, "r");
            int r4 = GetIntParam(p, "r4");
            string answer = $"-{r}; {r}";

            var s = BuildFractionalBiquadBasic(p, difficulty);
            s.TemplateId = "biquadratic-basic";
            return s;
        }

        private static StructuredSolution BuildBiquadraticStandard(
            Dictionary<string, object> p,
            string difficulty)
        {
            var s = BuildFractionalBiquadMedium(p, difficulty);
            s.TemplateId = "biquadratic-standard";
            return s;
        }

        private static StructuredSolution BuildBiquadraticHard(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r1 = GetIntParam(p, "r1");
            int r2 = GetIntParam(p, "r2");
            int B = GetIntParam(p, "B");
            int C = GetIntParam(p, "C");

            string answer = $"-{r2}; -{r1}; {r1}; {r2}";

            var s = new StructuredSolution
            {
                TemplateId = "biquadratic-hard-vieta",
                MethodName = "Решение биквадратного уравнения заменой t=x^2 и теоремой Виета",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Выполняем замену",
                @"t=x^2",
                @"t=x^2,\quad t\geq0",
                "Понижаем степень уравнения."
            );

            s.AddStep(
                "Решаем квадратное уравнение",
                null,
                $@"t^2-{B}t+{C}=0,\quad t_1={r1 * r1},\quad t_2={r2 * r2}",
                "Используем теорему Виета."
            );

            s.AddStep(
                "Находим корни x",
                null,
                $@"x=\pm{r1},\quad x=\pm{r2}",
                "Возвращаемся от t к x."
            );

            return s;
        }

        private static StructuredSolution BuildIntegerStandardForm(
            Dictionary<string, object> p,
            string difficulty)
        {
            int m = GetIntParam(p, "m");
            int power = GetIntParam(p, "power");
            int number = GetIntParam(p, "number");
            string answer = $"{m} \\cdot 10^{{{power}}}";

            var s = new StructuredSolution
            {
                TemplateId = "integer-powers-standard-form",
                MethodName = "Запись числа в стандартном виде",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Выделяем коэффициент",
                null,
                $@"{number}={m}\cdot10^{power}",
                "Представляем число как произведение числа от 1 до 10 и степени десяти."
            );

            s.AddStep(
                "Получаем стандартный вид",
                null,
                $@"{answer}",
                "Записываем итоговую форму."
            );

            return s;
        }

        private static StructuredSolution BuildIntegerFractionNegative(
            Dictionary<string, object> p,
            string difficulty)
        {
            int den = GetIntParam(p, "den");
            int power = GetIntParam(p, "power");
            int answer = GetIntParam(p, "answer");

            var s = new StructuredSolution
            {
                TemplateId = "integer-powers-fraction-negative",
                MethodName = "Степень с отрицательным показателем",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            s.AddStep(
                "Используем отрицательный показатель",
                null,
                $"\\left(\\frac{{1}}{{{den}}}\\right)^{{-{power}}}"
                    + $" = {den}^{{{power}}}",
                "При отрицательном показателе дробь переворачивается."
            );

            s.AddStep(
                "Вычисляем степень",
                null,
                $"{den}^{power}={answer}",
                "Получаем числовой результат."
            );

            return s;
        }

        private static StructuredSolution BuildIntegerNegativeProduct(
            Dictionary<string, object> p,
            string difficulty)
        {
            int p1 = GetIntParam(p, "p1");
            int p2 = GetIntParam(p, "p2");
            int answer = GetIntParam(p, "answer");

            var s = new StructuredSolution
            {
                TemplateId = "integer-powers-negative-product",
                MethodName = "Сложение показателей степеней с одинаковым основанием",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            s.AddStep(
                "Объединяем степени",
                null,
                $@"2^{{-{p2}}}\cdot2^{{{p1 + p2}}}=2^{{-{p2}+{p1 + p2}}}",
                "При умножении степени с одинаковым основанием показатели складываются."
            );

            s.AddStep(
                "Вычисляем результат",
                null,
                $@"2^{p1}={answer}",
                "Получаем окончательный ответ."
            );

            return s;
        }

        private static StructuredSolution BuildWordRectangleArea(
            Dictionary<string, object> p,
            string difficulty)
        {
            int width = GetIntParam(p, "width");
            int delta = GetIntParam(p, "delta");
            int length = GetIntParam(p, "length");
            int area = GetIntParam(p, "area");

            var s = new StructuredSolution
            {
                TemplateId = "word-quadratic-rectangle-area",
                MethodName = "Составление квадратного уравнения по условию задачи",
                Difficulty = difficulty,
                FinalAnswerLatex = width.ToString(),
                FinalAnswerPlain = width.ToString()
            };

            s.AddStep(
                "Обозначаем ширину",
                null,
                @"x=\text{ширина}",
                "Длину выражаем через ширину."
            );

            s.AddStep(
                "Составляем уравнение площади",
                null,
                $@"x(x+{delta})={area}",
                "Площадь прямоугольника равна произведению длины и ширины."
            );

            s.AddStep(
                "Находим положительный корень",
                null,
                $@"x={width}",
                $"Физический смысл задачи оставляет положительный корень."
            );

            return s;
        }

        private static StructuredSolution BuildWorkJoint(
            Dictionary<string, object> p,
            string difficulty)
        {
            int t1 = GetIntParam(p, "t1");
            int t2 = GetIntParam(p, "t2");
            int total = GetIntParam(p, "T");

            var s = new StructuredSolution
            {
                TemplateId = "work-problems-joint",
                MethodName = "Решение задачи на совместную работу",
                Difficulty = difficulty,
                FinalAnswerLatex = total.ToString(),
                FinalAnswerPlain = total.ToString()
            };

            s.AddStep(
                "Находим производительность бригад",
                null,
                $@"\frac1{{{t1}}}+\frac1{{{t2}}}",
                "Производительность — доля работы, выполняемая за один день."
            );

            s.AddStep(
                "Складываем производительности",
                null,
                $@"\frac1{{{t1}}}+\frac1{{{t2}}}=\frac1{{{total}}}",
                "Совместная работа выполняется с суммарной производительностью."
            );

            s.AddStep(
                "Получаем ответ",
                null,
                $@"T={total}",
                "Находим время совместной работы."
            );

            return s;
        }

        private static StructuredSolution BuildWorkRateDifference(
            Dictionary<string, object> p,
            string difficulty)
        {
            int t1 = GetIntParam(p, "t1");
            int t2 = GetIntParam(p, "t2");
            int delta = t1 - t2;
            int total = GetIntParam(p, "total");
            int answer = GetIntParam(p, "answer");

            var s = new StructuredSolution
            {
                TemplateId = "work-problem-rate-difference",
                MethodName = "Составление дробно-рационального уравнения на совместную работу",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            s.AddStep(
                "Обозначаем время второй бригады",
                null,
                $@"x,\quad t_1=x+{delta}",
                "Первая бригада работает на заданное число дней дольше."
            );

            s.AddStep(
                "Составляем уравнение производительности",
                null,
                $@"\frac1x+\frac1{{x+{delta}}}=\frac1{{{total}}}",
                "Сумма производительностей равна совместной производительности."
            );

            s.AddStep(
                "Выбираем положительный корень",
                null,
                $@"x={answer}",
                "Отрицательное значение времени отбрасывается."
            );

            return s;
        }

        // ----------------------------------------------------------------------
        // Полиномы, формулы сокращённого умножения, разложение на множители
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildPolyCombineLikeTerms(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a1 = Convert.ToInt32(parameters["a1"]);
            int a2 = Convert.ToInt32(parameters["a2"]);
            int b1 = Convert.ToInt32(parameters["b1"]);
            int b2 = Convert.ToInt32(parameters["b2"]);
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "poly-combine-like-terms",
                MethodName = "Приведение подобных слагаемых",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            int aResult = a1 - a2;
            int bResult = b1 + b2;

            sol.AddStep(
                "Собираем слагаемые с a",
                $"{a1}a - {a2}a",
                $"({a1} - {a2})a = {aResult}a"
            );

            sol.AddStep(
                "Собираем слагаемые с b",
                $"{b1}b + {b2}b",
                $"({b1} + {b2})b = {bResult}b"
            );

            sol.AddStep(
                "Записываем результат",
                "Приводим подобные слагаемые",
                answer
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildPolyMonomTimesBinom(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int c = Convert.ToInt32(parameters["c"]);
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "poly-monom-times-binom",
                MethodName = "Умножение одночлена на многочлен",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Умножение на первый член",
                $"{a}x \\cdot {b}x^2",
                $"{a}x \\cdot {b}x^2 = {a * b}x^3"
            );

            sol.AddStep(
                "Умножение на второй член",
                $"{a}x \\cdot (-{c})",
                $"{a}x \\cdot (-{c}) = -{a * c}x"
            );

            sol.AddStep(
                "Сборка результата",
                "Объединяем полученные одночлены",
                $"{answer}"
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildMonomCubeDivision(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int coefficient = Convert.ToInt32(parameters["coefficient"]);
            int power = Convert.ToInt32(parameters["power"]);
            int denominatorCoefficient = Convert.ToInt32(parameters["denominatorCoefficient"]);
            int denominatorPower = Convert.ToInt32(parameters["denominatorPower"]);
            int answerCoefficient = Convert.ToInt32(parameters["answerCoefficient"]);
            int answerPower = Convert.ToInt32(parameters["answerPower"]);
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "monom-cube-division",
                MethodName = "Возведение одночлена в степень и деление одночленов",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            int cubeCoefficient = -(coefficient * coefficient * coefficient);
            int cubePower = 3 * power;

            sol.AddStep(
                "Возведение одночлена в куб",
                $"(-{coefficient}x^{power})^3",
                $"(-{coefficient}x^{power})^3 = {cubeCoefficient}x^{cubePower}"
            );

            sol.AddStep(
                "Деление коэффициентов",
                $"{cubeCoefficient} : {denominatorCoefficient}",
                $"{cubeCoefficient} : {denominatorCoefficient} = {answerCoefficient}"
            );

            sol.AddStep(
                "Вычитание показателей степени",
                $"x^{cubePower} : x^{denominatorPower}",
                $"x^{cubePower - denominatorPower}"
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        private static StructuredSolution BuildSquareBinomial(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int sign = GetIntParam(p, "sign");
            string answer = p["answer"].ToString();

            string signText = sign < 0 ? "-" : "+";
            int middle = 2 * a * b;
            int constant = b * b;

            var s = new StructuredSolution
            {
                TemplateId = "mult-formula-square-binomial",
                MethodName = "Квадрат суммы или разности",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Применяем формулу квадрата двучлена",
                null,
                $"({a}x{signText}{b})^2=({a}x)^2{signText}2\\cdot({a}x)\\cdot{b}+{b}^2",
                "$(u\\pm v)^2=u^2\\pm2uv+v^2$."
            );

            s.AddStep(
                "Выполняем вычисления",
                null,
                $"{a * a}x^2{signText}{middle}x+{constant}={answer}",
                "Вычисляем коэффициенты итогового многочлена."
            );

            return s;
        }

        private static StructuredSolution BuildDifferenceSquares(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            long answer = Convert.ToInt64(p["answer"]);

            var s = new StructuredSolution
            {
                TemplateId = "mult-formula-diff-squares",
                MethodName = "Разность квадратов",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            s.AddStep(
                "Применяем формулу разности квадратов",
                null,
                $"{a}^2-{b}^2=({a}-{b})({a}+{b})",
                "$u^2-v^2=(u-v)(u+v)$."
            );

            s.AddStep(
                "Вычисляем значение",
                null,
                $"({a}-{b})({a}+{b})={a - b}\\cdot{a + b}={answer}",
                "Выполняем умножение."
            );

            return s;
        }

        private static StructuredSolution BuildMultFormulaSimplifyMix(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int coeffX = GetIntParam(p, "coeffX");
            int constant = GetIntParam(p, "constant");
            string answer = p["answer"].ToString();

            var s = new StructuredSolution
            {
                TemplateId = "mult-formula-simplify-mix",
                MethodName = "Применение формул сокращённого умножения",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Раскрываем разность квадратов",
                null,
                $"(x-{a})(x+{a})=x^2-{a * a}",
                "Используем формулу разности квадратов."
            );

            s.AddStep(
                "Раскрываем квадрат разности",
                null,
                $"(x-{b})^2=x^2-{2 * b}x+{b * b}",
                "Используем формулу квадрата разности."
            );

            s.AddStep(
                "Вычитаем выражения",
                null,
                $"(x^2-{a * a})-(x^2-{2 * b}x+{b * b})={coeffX}x{(constant < 0 ? "-" : "+")}{Math.Abs(constant)}",
                "Приводим подобные слагаемые."
            );

            s.AddStep(
                "Получаем ответ",
                null,
                answer,
                "Итоговая упрощённая форма."
            );

            return s;
        }

        private static StructuredSolution BuildFactoringCommonMonomial(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int factor = GetIntParam(p, "factor");
            string answer = p["answer"].ToString();

            var s = new StructuredSolution
            {
                TemplateId = "factoring-common-monomial-direct",
                MethodName = "Вынесение общего множителя",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Находим общий множитель",
                null,
                $"{k * factor}x+{k}y={k}({factor}x+y)",
                "Выносим общий множитель $k$."
            );

            s.AddStep(
                "Получаем разложение",
                null,
                answer,
                "Выражение представлено в виде произведения."
            );

            return s;
        }

        private static StructuredSolution BuildFactoringCommonAndDiffSquares(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int r = GetIntParam(p, "r");
            string answer = p["answer"].ToString();

            var s = new StructuredSolution
            {
                TemplateId = "factoring-common-and-diff-squares",
                MethodName = "Общий множитель и разность квадратов",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Выносим общий множитель",
                null,
                $"{k}x^2-{k * r * r}={k}(x^2-{r * r})",
                "Выносим $k$ за скобки."
            );

            s.AddStep(
                "Применяем разность квадратов",
                null,
                $"{k}(x^2-{r * r})={k}(x-{r})(x+{r})",
                "$x^2-r^2=(x-r)(x+r)$."
            );

            return s;
        }

        private static StructuredSolution BuildFactoringGroupingFourTerms(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            string sign = p.ContainsKey("sign")
                ? p["sign"].ToString()
                : "-";

            string answer = p["answer"].ToString();

            var s = new StructuredSolution
            {
                TemplateId = "factoring-grouping-four-terms",
                MethodName = "Разложение способом группировки",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Группируем слагаемые",
                null,
                $"({a}x+{a}y)-({b}x+{b}y)",
                "Объединяем слагаемые попарно."
            );

            s.AddStep(
                "Выносим общий двучлен",
                null,
                $"{a}(x+y)-{b}(x+y)=({a}-{b})(x+y)",
                "В обеих группах появляется общий множитель $(x+y)$."
            );

            s.AddStep(
                "Упрощаем коэффициент",
                null,
                answer,
                "Выполняем вычитание коэффициентов."
            );

            return s;
        }

        private static StructuredSolution BuildLinearFuncYIntercept(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int b = GetIntParam(p, "b");
            string answer = p["answer"].ToString();

            var s = new StructuredSolution
            {
                TemplateId = "linear-func-y-intercept",
                MethodName = "Нахождение точки пересечения с осью Oy",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Подставляем x = 0",
                null,
                $"y={k}\\cdot0+({b})={b}",
                "На оси ординат $x=0$."
            );

            s.AddStep(
                "Записываем координаты точки",
                null,
                $"(0;{b})",
                "Получаем точку пересечения с осью $Oy$."
            );

            return s;
        }

        private static StructuredSolution BuildLinearFuncFindZero(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int b = GetIntParam(p, "b");
            int x = GetIntParam(p, "x");

            var s = new StructuredSolution
            {
                TemplateId = "linear-func-find-zero",
                MethodName = "Нахождение нуля линейной функции",
                Difficulty = difficulty,
                FinalAnswerLatex = x.ToString(),
                FinalAnswerPlain = x.ToString()
            };

            s.AddStep(
                "Приравниваем функцию к нулю",
                null,
                $"{k}x{(b >= 0 ? "+" : "-")}{Math.Abs(b)}=0",
                "Нуль функции соответствует $y=0$."
            );

            s.AddStep(
                "Решаем уравнение",
                null,
                $"x={x}",
                "Получаем абсциссу нуля функции."
            );

            return s;
        }

        private static StructuredSolution BuildLinearFuncIntersection(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k1 = GetIntParam(p, "k1");
            int b1 = GetIntParam(p, "b1");
            int k2 = GetIntParam(p, "k2");
            int b2 = GetIntParam(p, "b2");
            int x = GetIntParam(p, "x");
            int y = GetIntParam(p, "y");

            string answer = $"({x}; {y})";

            var s = new StructuredSolution
            {
                TemplateId = "linear-func-intersection-point",
                MethodName = "Нахождение точки пересечения графиков",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Приравниваем правые части",
                null,
                $"{k1}x{(b1 >= 0 ? "+" : "-")}{Math.Abs(b1)}={k2}x{(b2 >= 0 ? "+" : "-")}{Math.Abs(b2)}",
                "В точке пересечения значения функций равны."
            );

            s.AddStep(
                "Находим x",
                null,
                $"x={x}",
                "Решаем линейное уравнение."
            );

            s.AddStep(
                "Находим y",
                null,
                $"y={y}",
                "Подставляем найденное значение $x$."
            );

            return s;
        }

        private static StructuredSolution BuildLinearSystemSimpleSumDiff(
            Dictionary<string, object> p,
            string difficulty)
        {
            int sum = GetIntParam(p, "sum");
            int diff = GetIntParam(p, "diff");
            int x = GetIntParam(p, "x");
            int y = GetIntParam(p, "y");

            string answer = $"({x}; {y})";

            var s = new StructuredSolution
            {
                TemplateId = "linear-system-simple-sum-diff",
                MethodName = "Метод сложения",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Складываем уравнения",
                null,
                $"2x={sum + diff}\\Rightarrow x={x}",
                "При сложении переменная $y$ сокращается."
            );

            s.AddStep(
                "Находим y",
                null,
                $"y={sum}-{x}={y}",
                "Подставляем найденное значение $x$."
            );

            return s;
        }

        private static StructuredSolution BuildLinearSystemSubstitution(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int c1 = GetIntParam(p, "c1");
            int c2 = GetIntParam(p, "c2");
            int x = GetIntParam(p, "x");
            int y = GetIntParam(p, "y");

            string answer = $"({x}; {y})";

            var s = new StructuredSolution
            {
                TemplateId = "linear-system-substitution",
                MethodName = "Метод подстановки",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Выражаем x",
                null,
                $"x={c1}-{k}y",
                "Используем первое уравнение."
            );

            s.AddStep(
                "Подставляем во второе уравнение",
                null,
                $"2({c1}-{k}y)-y={c2}",
                "Подставляем выражение для $x$."
            );

            s.AddStep(
                "Находим переменные",
                null,
                $"x={x},\\quad y={y}",
                "Получаем решение системы."
            );

            return s;
        }

        private static StructuredSolution BuildLinearSystemMultipliedAddition(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a1 = GetIntParam(p, "a1");
            int b1 = GetIntParam(p, "b1");
            int c1 = GetIntParam(p, "c1");
            int a2 = GetIntParam(p, "a2");
            int b2 = GetIntParam(p, "b2");
            int c2 = GetIntParam(p, "c2");
            int x = GetIntParam(p, "x");
            int y = GetIntParam(p, "y");

            string answer = $"({x}; {y})";

            var s = new StructuredSolution
            {
                TemplateId = "linear-system-multiplied-addition",
                MethodName = "Метод сложения с предварительным умножением",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            s.AddStep(
                "Домножаем уравнения",
                null,
                $"{a1}x+{b1}y={c1},\\quad {a2}x+{b2}y={c2}",
                "Подбираем множители для исключения одной переменной."
            );

            s.AddStep(
                "Складываем преобразованные уравнения",
                null,
                $"x={x}",
                "После сложения одна переменная исключается."
            );

            s.AddStep(
                "Находим вторую переменную",
                null,
                $"y={y}",
                "Подставляем найденное значение."
            );

            return s;
        }

        // ----------------------------------------------------------------------
        // Геометрия: отрезки, углы, треугольники
        // ----------------------------------------------------------------------

        private static StructuredSolution BuildMeasureSegmentDirectSum(
            Dictionary<string, object> p,
            string difficulty)
        {
            int ac = GetIntParam(p, "ac");
            int cb = GetIntParam(p, "cb");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "measure-segment-direct-sum",
                MethodName = "Сложение частей отрезка",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Связь частей и целого отрезка",
                "AB = AC + CB",
                $"AB = {ac} + {cb}",
                "Если точка C лежит между A и B, длина всего отрезка равна сумме длин его частей."
            );

            sol.AddStep(
                "Вычисление",
                null,
                $"AB = {ac} + {cb} = {answer}",
                "Складываем длины двух частей."
            );

            return sol;
        }

        private static StructuredSolution BuildMeasureSegmentRatio(
            Dictionary<string, object> p,
            string difficulty)
        {
            int total = GetIntParam(p, "total");
            int m = GetIntParam(p, "m");
            int n = GetIntParam(p, "n");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "measure-segment-ratio",
                MethodName = "Деление отрезка в заданном отношении",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Введение единичной части",
                "AC = mx,\\quad CB = nx",
                $"AC = {m}x,\\quad CB = {n}x",
                "Представим части отрезка пропорциональными заданным числам."
            );

            sol.AddStep(
                "Составление уравнения",
                null,
                $"({m} + {n})x = {total}",
                "Сумма частей равна длине всего отрезка."
            );

            int unit = total / (m + n);

            sol.AddStep(
                "Нахождение одной части",
                null,
                $"x = {total} : {m + n} = {unit}",
                "Делим длину всего отрезка на сумму коэффициентов отношения."
            );

            sol.AddStep(
                "Нахождение искомой части",
                null,
                $"AC = {m} \\cdot {unit} = {answer}",
                "Умножаем единичную часть на первый коэффициент отношения."
            );

            return sol;
        }

        private static StructuredSolution BuildMeasureDistanceBetweenMidpoints(
            Dictionary<string, object> p,
            string difficulty)
        {
            int ab = GetIntParam(p, "ab");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "measure-distance-between-midpoints",
                MethodName = "Расстояние между серединами частей отрезка",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Использование свойства середин",
                "AM = \\frac{AC}{2},\\quad CN = \\frac{CB}{2}",
                "M и N — середины частей AC и CB.",
                "Каждая середина делит соответствующий отрезок пополам."
            );

            sol.AddStep(
                "Связь MN с исходным отрезком",
                "MN = \\frac{AC}{2} + \\frac{CB}{2}",
                $"MN = \\frac{{AC + CB}}{{2}} = \\frac{{AB}}{{2}}",
                "Расстояние между серединами соседних частей отрезка равно половине длины всего отрезка."
            );

            sol.AddStep(
                "Вычисление",
                null,
                $"MN = {ab} : 2 = {answer}",
                "Подставляем длину исходного отрезка."
            );

            return sol;
        }

        private static StructuredSolution BuildAdjacentAnglesDirectSub(
            Dictionary<string, object> p,
            string difficulty)
        {
            int angle = GetIntParam(p, "angle");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "adjacent-angles-direct-sub",
                MethodName = "Смежные углы",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Свойство смежных углов",
                "α + β = 180^\\circ",
                $"α + {angle}^\\circ = 180^\\circ",
                "Сумма смежных углов равна 180°."
            );

            sol.AddStep(
                "Нахождение второго угла",
                null,
                $"{angle}^\\circ + β = 180^\\circ",
                "Выразим неизвестный угол."
            );

            sol.AddStep(
                "Вычисление",
                null,
                $"β = 180^\\circ - {angle}^\\circ = {answer}^\\circ",
                "Вычитаем известный угол из 180°."
            );

            return sol;
        }

        private static StructuredSolution BuildAdjacentAnglesRatio(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetIntParam(p, "k");
            int small = GetIntParam(p, "small");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "adjacent-angles-ratio",
                MethodName = "Смежные углы через отношение",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Выражение углов через одну величину",
                "α = x,\\quad β = kx",
                $"α = x,\\quad β = {k}x",
                "По условию один смежный угол в k раз больше другого."
            );

            sol.AddStep(
                "Составление уравнения",
                "α + β = 180^\\circ",
                $"x + {k}x = 180^\\circ",
                "Сумма смежных углов равна 180°."
            );

            sol.AddStep(
                "Нахождение меньшего угла",
                null,
                $"x = {small}^\\circ",
                "Решаем линейное уравнение."
            );

            sol.AddStep(
                "Нахождение большего угла",
                null,
                $"β = {k} \\cdot {small}^\\circ = {answer}^\\circ",
                "Умножаем меньший угол на коэффициент отношения."
            );

            return sol;
        }

        private static StructuredSolution BuildVerticalSumThreeAngles(
            Dictionary<string, object> p,
            string difficulty)
        {
            int sumThree = GetIntParam(p, "sumThree");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "vertical-sum-three-angles",
                MethodName = "Углы при пересечении двух прямых",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Сумма углов вокруг точки",
                "α_1 + α_2 + α_3 + α_4 = 360^\\circ",
                $"α_1 + α_2 + α_3 + α_4 = 360^\\circ",
                "Сумма четырех углов, образованных двумя пересекающимися прямыми, равна 360°."
            );

            sol.AddStep(
                "Использование данных условия",
                null,
                $"{sumThree}^\\circ + α_4 = 360^\\circ",
                "Три угла вместе дают указанную в условии сумму."
            );

            sol.AddStep(
                "Нахождение четвертого угла",
                null,
                $"α_4 = 360^\\circ - {sumThree}^\\circ = {answer}^\\circ",
                "Вычитаем сумму трех известных углов из 360°."
            );

            return sol;
        }

        private static StructuredSolution BuildParallelSecantInteriorAngles(
            Dictionary<string, object> p,
            string difficulty)
        {
            int angle = GetIntParam(p, "angle");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "parallel-secant-interior-angles",
                MethodName = "Внутренние односторонние углы",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Теорема о внутренних односторонних углах",
                "α + β = 180^\\circ",
                $"α + {angle}^\\circ = 180^\\circ",
                "При пересечении параллельных прямых секущей сумма внутренних односторонних углов равна 180°."
            );

            sol.AddStep(
                "Вычисление второго угла",
                null,
                $"β = 180^\\circ - {angle}^\\circ = {answer}^\\circ",
                "Вычитаем известный угол из 180°."
            );

            return sol;
        }

        private static StructuredSolution BuildParallelSecantAlternateSum(
            Dictionary<string, object> p,
            string difficulty)
        {
            int sum = GetIntParam(p, "sum");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "parallel-secant-alternate-sum",
                MethodName = "Накрест лежащие углы",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Свойство накрест лежащих углов",
                "α = β",
                "α и β — накрест лежащие углы при параллельных прямых.",
                "Накрест лежащие углы при параллельных прямых равны."
            );

            sol.AddStep(
                "Использование суммы",
                null,
                $"α + β = {sum}^\\circ",
                "По условию сумма двух равных углов известна."
            );

            sol.AddStep(
                "Нахождение каждого угла",
                null,
                $"2α = {sum}^\\circ \\implies α = {sum} : 2 = {answer}^\\circ",
                "Делим сумму двух равных углов пополам."
            );

            return sol;
        }

        private static StructuredSolution BuildParallelSecantInteriorRatio(
            Dictionary<string, object> p,
            string difficulty)
        {
            int m = GetIntParam(p, "m");
            int n = GetIntParam(p, "n");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "parallel-secant-interior-ratio",
                MethodName = "Внутренние односторонние углы через отношение",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            int unit = 180 / (m + n);

            sol.AddStep(
                "Выражение углов через одну величину",
                "α = mx,\\quad β = nx",
                $"α = {m}x,\\quad β = {n}x",
                "Углы относятся как m:n."
            );

            sol.AddStep(
                "Использование свойства параллельных прямых",
                "α + β = 180^\\circ",
                $"({m} + {n})x = 180^\\circ",
                "Внутренние односторонние углы в сумме дают 180°."
            );

            sol.AddStep(
                "Нахождение одной части",
                null,
                $"x = 180 : ({m} + {n}) = {unit}",
                "Делим 180° на сумму коэффициентов."
            );

            sol.AddStep(
                "Нахождение большего угла",
                null,
                $"β = {n} \\cdot {unit}^\\circ = {answer}^\\circ",
                "Больший угол соответствует большему коэффициенту."
            );

            return sol;
        }

        private static StructuredSolution BuildTriangleExternalAngle(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-external-angle",
                MethodName = "Внешний угол треугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Теорема о внешнем угле",
                "γ_{ext} = α + β",
                $"γ_{{ext}} = {a}^\\circ + {b}^\\circ",
                "Внешний угол треугольника равен сумме двух внутренних углов, не смежных с ним."
            );

            sol.AddStep(
                "Вычисление",
                null,
                $"γ_{{ext}} = {a}^\\circ + {b}^\\circ = {answer}^\\circ",
                "Складываем два известных внутренних угла."
            );

            return sol;
        }

        private static StructuredSolution BuildTriangleIsoscelesBaseAngle(
            Dictionary<string, object> p,
            string difficulty)
        {
            int vertex = GetIntParam(p, "vertex");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-isosceles-base-angle",
                MethodName = "Углы равнобедренного треугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Свойство углов равнобедренного треугольника",
                "α = β",
                "Два угла при основании равны.",
                "В равнобедренном треугольнике углы при основании равны."
            );

            sol.AddStep(
                "Сумма углов треугольника",
                "α + β + γ = 180^\\circ",
                $"2α + {vertex}^\\circ = 180^\\circ",
                "Сумма трех внутренних углов треугольника равна 180°."
            );

            sol.AddStep(
                "Нахождение угла при основании",
                null,
                $"α = (180^\\circ - {vertex}^\\circ) : 2 = {answer}^\\circ",
                "После вычитания вершины делим остаток поровну между двумя равными углами."
            );

            return sol;
        }

        private static StructuredSolution BuildTriangleAnglesRatio(
            Dictionary<string, object> p,
            string difficulty)
        {
            int m = GetIntParam(p, "m");
            int n = GetIntParam(p, "n");
            int k = GetIntParam(p, "k");
            int answer = GetIntParam(p, "answer");

            int unit = 180 / (m + n + k);

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-angles-ratio",
                MethodName = "Углы треугольника через заданное отношение",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Выражение углов",
                "α = mx,\\quad β = nx,\\quad γ = kx",
                $"α = {m}x,\\quad β = {n}x,\\quad γ = {k}x",
                "Записываем углы пропорционально их коэффициентам."
            );

            sol.AddStep(
                "Сумма углов треугольника",
                "α + β + γ = 180^\\circ",
                $"({m} + {n} + {k})x = 180^\\circ",
                "Сумма внутренних углов любого треугольника равна 180°."
            );

            sol.AddStep(
                "Нахождение одной части",
                null,
                $"x = 180 : ({m} + {n} + {k}) = {unit}",
                "Находим величину одной условной части."
            );

            sol.AddStep(
                "Нахождение искомого угла",
                null,
                $"γ = {k} \\cdot {unit}^\\circ = {answer}^\\circ",
                "Умножаем единичную часть на соответствующий коэффициент."
            );

            return sol;
        }

        private static StructuredSolution BuildTriangleIsoscelesFindSide(
            Dictionary<string, object> p,
            string difficulty)
        {
            int perimeter = GetIntParam(p, "perimeter");
            int baseSide = GetIntParam(p, "base");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-isosceles-find-side",
                MethodName = "Нахождение боковой стороны равнобедренного треугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Свойство равнобедренного треугольника",
                "a = a",
                $"Боковые стороны равны: a и a.",
                "В равнобедренном треугольнике две боковые стороны имеют одинаковую длину."
            );

            sol.AddStep(
                "Формула периметра",
                "P = 2a + b",
                $"{perimeter} = 2a + {baseSide}",
                "Периметр равен сумме двух равных боковых сторон и основания."
            );

            sol.AddStep(
                "Решение",
                null,
                $"2a = {perimeter} - {baseSide} = {perimeter - baseSide}",
                "Вычитаем длину основания."
            );

            sol.AddStep(
                "Нахождение боковой стороны",
                null,
                $"a = {answer}",
                "Делим полученное значение на 2."
            );

            return sol;
        }

        private static StructuredSolution BuildTriangleIsoscelesRatioSides(
            Dictionary<string, object> p,
            string difficulty)
        {
            int baseSide = GetIntParam(p, "base");
            int k = GetIntParam(p, "k");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-isosceles-ratio-sides",
                MethodName = "Отношение боковой стороны и основания",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Использование отношения",
                "a = kb",
                $"a = {k} \\cdot {baseSide}",
                "По условию боковая сторона в k раз больше основания."
            );

            sol.AddStep(
                "Вычисление боковой стороны",
                null,
                $"a = {k} \\cdot {baseSide} = {answer}",
                "Умножаем основание на коэффициент отношения."
            );

            return sol;
        }

        private static StructuredSolution BuildTriangleIsoscelesMedianPerimeter(
            Dictionary<string, object> p,
            string difficulty)
        {
            int baseSide = GetIntParam(p, "base");
            int median = GetIntParam(p, "median");
            int halfBase = GetIntParam(p, "halfBase");
            int equalSide = GetIntParam(p, "equalSide");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-isosceles-median-perimeter",
                MethodName = "Медиана и периметр равнобедренного треугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Свойство медианы к основанию",
                "BD = DC",
                $"BD = DC = {halfBase}",
                "В равнобедренном треугольнике медиана к основанию делит основание пополам."
            );

            sol.AddStep(
                "Применение теоремы Пифагора",
                "a^2 = m^2 + \\left(\\frac{b}{2}\\right)^2",
                $"{equalSide}^2 = {median}^2 + {halfBase}^2",
                "Медиана к основанию является также высотой, поэтому образуется прямоугольный треугольник."
            );

            sol.AddStep(
                "Нахождение боковой стороны",
                null,
                $"a = {equalSide}",
                "Вычисляем гипотенузу получившегося прямоугольного треугольника."
            );

            sol.AddStep(
                "Вычисление периметра",
                "P = 2a + b",
                $"P = 2 \\cdot {equalSide} + {baseSide} = {answer}",
                "Периметр равен сумме двух боковых сторон и основания."
            );

            return sol;
        }

        private static StructuredSolution BuildQuadrilateralParallelogramBisectorPerimeter(
            Dictionary<string, object> p,
            string difficulty)
        {
            int seg1 = GetIntParam(p, "seg1");
            int seg2 = GetIntParam(p, "seg2");
            int aSide = GetIntParam(p, "aSide");
            int bSide = GetIntParam(p, "bSide");
            int answer = GetIntParam(p, "answer");

            var solution = new StructuredSolution
            {
                TemplateId = "quadrilateral-parallelogram-bisector-perimeter",
                MethodName = "Периметр параллелограмма с биссектрисой угла",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            solution.AddStep(
                "Определяем меньшую сторону",
                null,
                $"a = {seg1}\\text{{ см}}",
                "Биссектриса угла параллелограмма отсекает равнобедренный треугольник, поэтому меньшая сторона равна заданному отрезку."
            );

            solution.AddStep(
                "Определяем большую сторону",
                null,
                $"b = {seg1} + {seg2} = {bSide}\\text{{ см}}",
                "Большая сторона равна сумме двух соответствующих отрезков."
            );

            solution.AddStep(
                "Находим периметр",
                null,
                $"P = 2({aSide} + {bSide}) = {answer}\\text{{ см}}",
                "Периметр параллелограмма равен удвоенной сумме двух соседних сторон."
            );

            return solution;
        }

        private static StructuredSolution BuildRhombusPerimeterViaDiagonals(
            Dictionary<string, object> p,
            string difficulty)
        {
            int d1 = GetIntParam(p, "d1");
            int d2 = GetIntParam(p, "d2");
            int side = GetIntParam(p, "side");
            int answer = GetIntParam(p, "answer");

            var solution = new StructuredSolution
            {
                TemplateId = "rhombus-perimeter-via-diagonals",
                MethodName = "Нахождение периметра ромба по диагоналям",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            solution.AddStep(
                "Находим половины диагоналей",
                null,
                $"\\frac{{{d1}}}{{2}} = {d1 / 2},\\quad \\frac{{{d2}}}{{2}} = {d2 / 2}",
                "Диагонали ромба точкой пересечения делятся пополам."
            );

            solution.AddStep(
                "Находим сторону ромба",
                null,
                $"a = \\sqrt{{({d1 / 2})^2 + ({d2 / 2})^2}} = {side}\\text{{ см}}",
                "Половины диагоналей и сторона ромба образуют прямоугольный треугольник, поэтому применяем теорему Пифагора."
            );

            solution.AddStep(
                "Находим периметр",
                null,
                $"P = 4a = 4 \\cdot {side} = {answer}\\text{{ см}}",
                "Все четыре стороны ромба равны."
            );

            return solution;
        }

        private static StructuredSolution BuildParallelogramAnglesAdjacentSum(
            Dictionary<string, object> p,
            string difficulty)
        {
            int angle = GetIntParam(p, "angle");
            int answer = GetIntParam(p, "answer");

            var solution = new StructuredSolution
            {
                TemplateId = "parallelogram-angles-adjacent-sum",
                MethodName = "Смежные углы параллелограмма",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            solution.AddStep(
                "Используем свойство параллелограмма",
                "α + β = 180^\\circ",
                $"α + {angle}^\\circ = 180^\\circ",
                "Сумма двух смежных углов параллелограмма равна 180°."
            );

            solution.AddStep(
                "Находим второй угол",
                null,
                $"β = 180^\\circ - {angle}^\\circ = {answer}^\\circ",
                "Вычитаем известный угол из 180°."
            );

            return solution;
        }

        private static StructuredSolution BuildMidlineBetweenDiagonals(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "midline-between-diagonals",
                MethodName = "Нахождение части средней линии трапеции между диагоналями",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Использование свойства средней линии",
                "n = \\frac{a-b}{2}",
                $"n = \\frac{{{a}-{b}}}{{2}}",
                "Длина части средней линии трапеции, заключённой между диагоналями, равна полуразности оснований.",
                false
            );

            sol.AddStep(
                "Вычисление значения",
                $"\\frac{{{a}-{b}}}{{2}}",
                $"\\frac{{{a}-{b}}}{{2}} = {answer}\\text{{ см}}",
                "Подставляем известные значения оснований.",
                true
            );

            return sol;
        }

        private static StructuredSolution BuildMidlineFindLargerBase(
            Dictionary<string, object> p,
            string difficulty)
        {
            int m = GetIntParam(p, "m");
            int a = GetIntParam(p, "a");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "midline-find-larger-base",
                MethodName = "Нахождение большего основания трапеции по средней линии",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Запись формулы средней линии",
                "m = \\frac{a+b}{2}",
                $"b = 2m-a",
                "Средняя линия трапеции равна полусумме оснований. Выразим большее основание.",
                false
            );

            sol.AddStep(
                "Подстановка значений",
                $"b = 2 \\cdot {m} - {a}",
                $"b = 2 \\cdot {m} - {a} = {answer}\\text{{ см}}",
                "Подставляем известные значения средней линии и меньшего основания.",
                true
            );

            return sol;
        }

        private static StructuredSolution BuildMidlineFindAverage(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int answer = GetIntParam(p, "answer");

            var sol = new StructuredSolution
            {
                TemplateId = "midline-find-average",
                MethodName = "Нахождение средней линии трапеции",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Запись формулы средней линии",
                "m = \\frac{a+b}{2}",
                $"m = \\frac{{{a}+{b}}}{{2}}",
                "Средняя линия трапеции равна полусумме её оснований.",
                false
            );

            sol.AddStep(
                "Вычисление средней линии",
                $"\\frac{{{a}+{b}}}{{2}}",
                $"m = \\frac{{{a}+{b}}}{{2}} = {answer}\\text{{ см}}",
                "Подставляем длины оснований и вычисляем результат.",
                true
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Темы 48–52
        // ----------------------------------------------------------------------

        private static StructuredSolution BuildInscribedCentralAngleHalf(
            Dictionary<string, object> p,
            string difficulty)
        {
            int central = GetIntParam(p, "central");
            int answer = central / 2;

            var sol = new StructuredSolution
            {
                TemplateId = "inscribed-central-angle-half",
                MethodName = "Вписанный и центральный углы",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Используем связь центрального и вписанного углов",
                "\\alpha_{\\text{впис}} = \\frac{\\alpha_{\\text{центр}}}{2}",
                $"\\alpha_{{\\text{{впис}}}} = \\frac{{{central}^\\circ}}{{2}}",
                "Вписанный угол, опирающийся на ту же дугу, в два раза меньше центрального."
            );

            sol.AddStep(
                "Вычисляем угол",
                null,
                $"\\alpha_{{\\text{{впис}}}} = {answer}^\\circ",
                "Делим величину центрального угла на 2."
            );

            return sol;
        }

        private static StructuredSolution BuildChordsIntersectionTheorem(
            Dictionary<string, object> p,
            string difficulty)
        {
            int am = GetIntParam(p, "am");
            int mb = GetIntParam(p, "mb");
            int cm = GetIntParam(p, "cm");

            int answer = am * mb / cm;

            var sol = new StructuredSolution
            {
                TemplateId = "chords-intersection-theorem",
                MethodName = "Теорема о пересекающихся хордах",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Применяем теорему о пересекающихся хордах",
                "AM \\cdot MB = CM \\cdot MD",
                $"{am} \\cdot {mb} = {cm} \\cdot MD",
                "Произведения отрезков одной хорды и другой хорды равны."
            );

            sol.AddStep(
                "Вычисляем произведение известных отрезков",
                null,
                $"{am} \\cdot {mb} = {am * mb}",
                "Умножаем длины известных отрезков."
            );

            sol.AddStep(
                "Находим MD",
                null,
                $"MD = \\frac{{{am * mb}}}{{{cm}}} = {answer}",
                "Делим произведение AM·MB на известную длину CM."
            );

            return sol;
        }

        private static StructuredSolution BuildChordsAngleArcsSemisum(
            Dictionary<string, object> p,
            string difficulty)
        {
            int arc1 = GetIntParam(p, "arc1");
            int arc2 = GetIntParam(p, "arc2");

            int answer = (arc1 + arc2) / 2;

            var sol = new StructuredSolution
            {
                TemplateId = "chords-angle-arcs-semisum",
                MethodName = "Угол между пересекающимися хордами",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Используем свойство угла между хордами",
                "\\alpha = \\frac{\\widehat{AB}+\\widehat{CD}}{2}",
                $"\\alpha = \\frac{{{arc1}^\\circ + {arc2}^\\circ}}{{2}}",
                "Угол между пересекающимися хордами внутри окружности равен полусумме мер двух соответствующих дуг."
            );

            sol.AddStep(
                "Складываем меры дуг",
                null,
                $"{arc1}^\\circ + {arc2}^\\circ = {arc1 + arc2}^\\circ",
                "Находим сумму двух известных дуг."
            );

            sol.AddStep(
                "Делим сумму пополам",
                null,
                $"\\alpha = \\frac{{{arc1 + arc2}^\\circ}}{{2}} = {answer}^\\circ",
                "Получаем искомый угол."
            );

            return sol;
        }

        private static StructuredSolution BuildFuncDomainSimpleSqrt(
            Dictionary<string, object> p,
            string difficulty)
        {
            int kBase = GetIntParam(p, "kBase");
            int stepBase = GetIntParam(p, "stepBase");
            int bBase = GetIntParam(p, "bBase");

            string answer = $"[{stepBase}; +\\infty)";

            var sol = new StructuredSolution
            {
                TemplateId = "func-domain-simple-sqrt",
                MethodName = "Область определения функции с квадратным корнем",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Записываем условие существования корня",
                $"{kBase}x - {bBase} \\geq 0",
                $"${kBase}x - {bBase} \\geq 0$",
                "Подкоренное выражение должно быть неотрицательным."
            );

            sol.AddStep(
                "Решаем неравенство",
                null,
                $"{kBase}x \\geq {bBase} \\Rightarrow x \\geq {stepBase}",
                "Делим обе части неравенства на положительный коэффициент."
            );

            sol.AddStep(
                "Записываем область определения",
                null,
                $"D(y) = {answer}",
                "Правая граница бесконечности открыта, а число stepBase входит в область определения."
            );

            return sol;
        }

        private static StructuredSolution BuildFuncDomainSqrtDenominator(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int k = GetIntParam(p, "k");
            int b = GetIntParam(p, "b");

            string answer = $"({k}; +\\infty)";

            var sol = new StructuredSolution
            {
                TemplateId = "func-domain-sqrt-denominator",
                MethodName = "Область определения функции с корнем в знаменателе",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Учитываем ограничение знаменателя",
                $"{a}x - {b} > 0",
                $"{a}x - {b} > 0",
                "Подкоренное выражение стоит в знаменателе, поэтому оно должно быть строго положительным."
            );

            sol.AddStep(
                "Решаем неравенство",
                null,
                $"{a}x > {b} \\Rightarrow x > {k}",
                "При делении на положительный коэффициент знак неравенства сохраняется."
            );

            sol.AddStep(
                "Записываем область определения",
                null,
                $"D(y) = {answer}",
                "Точка x = k не входит в область определения, поэтому используется круглая скобка."
            );

            return sol;
        }

        private static StructuredSolution BuildFuncDomainSqrtAndFraction(
            Dictionary<string, object> p,
            string difficulty)
        {
            int a = GetIntParam(p, "a");
            int b = GetIntParam(p, "b");
            int c = GetIntParam(p, "c");
            int exc = GetIntParam(p, "exc");

            string answer = $"({c}; {exc}) \\cup ({exc}; +\\infty)";

            var sol = new StructuredSolution
            {
                TemplateId = "func-domain-sqrt-and-fraction",
                MethodName = "Область определения функции с корнем и дробью",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Ограничение от квадратного корня в знаменателе",
                $"{a}x - {b} > 0",
                $"{a}x - {b} > 0 \\Rightarrow x > {c}",
                "Выражение под корнем, расположенное в знаменателе, должно быть строго положительным."
            );

            sol.AddStep(
                "Ограничение от второго знаменателя",
                $"x - {exc} \\neq 0",
                $"x \\neq {exc}",
                "Знаменатель дроби не должен обращаться в ноль."
            );

            sol.AddStep(
                "Объединяем условия",
                null,
                $"x > {c},\\quad x \\neq {exc}",
                "Исключаем из полученного луча запрещённую точку."
            );

            sol.AddStep(
                "Записываем область определения",
                null,
                $"D(y) = {answer}",
                "Разбиваем луч x > c точкой x = exc на два промежутка."
            );

            return sol;
        }

        private static StructuredSolution BuildRadicalsNDirectSum(
            Dictionary<string, object> p,
            string difficulty)
        {
            int rootVal = GetIntParam(p, "rootVal");
            int p3 = GetIntParam(p, "p3");

            int answer = rootVal + 2;

            var sol = new StructuredSolution
            {
                TemplateId = "radicals-n-direct-sum",
                MethodName = "Вычисление корней различных степеней",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Вычисляем кубический корень",
                null,
                $"\\sqrt[3]{{{p3}}} = {rootVal}",
                $"{rootVal}^3 = {p3}, поэтому кубический корень равен {rootVal}."
            );

            sol.AddStep(
                "Вычисляем корень четвёртой степени",
                null,
                "\\sqrt[4]{16} = 2",
                "Так как 2^4 = 16, четвёртый корень из 16 равен 2."
            );

            sol.AddStep(
                "Складываем результаты",
                null,
                $"{rootVal} + 2 = {answer}",
                "Складываем найденные значения."
            );

            return sol;
        }

        private static StructuredSolution BuildRadicalsNProductAndSum(
            Dictionary<string, object> p,
            string difficulty)
        {
            int cubeBase = GetIntParam(p, "cubeBase");
            int fourthRoot = GetIntParam(p, "fourthRoot");

            int cubeSquare = cubeBase * cubeBase;
            int fourthRadicand = fourthRoot * fourthRoot * fourthRoot * fourthRoot;
            int answer = cubeBase + fourthRoot;

            var sol = new StructuredSolution
            {
                TemplateId = "radicals-n-product-and-sum",
                MethodName = "Умножение корней одинаковой степени и вычисление",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Объединяем кубические корни",
                null,
                $"\\sqrt[3]{{{cubeBase}}}\\cdot\\sqrt[3]{{{cubeSquare}}} = \\sqrt[3]{{{cubeBase * cubeSquare}}}",
                "Для корней одинаковой степени используем свойство произведения."
            );

            sol.AddStep(
                "Вычисляем кубический корень",
                null,
                $"\\sqrt[3]{{{cubeBase * cubeSquare}}} = {cubeBase}",
                $"Так как {cubeBase}^3 = {cubeBase * cubeSquare}."
            );

            sol.AddStep(
                "Вычисляем корень четвёртой степени",
                null,
                $"\\sqrt[4]{{{fourthRadicand}}} = {fourthRoot}",
                $"Так как {fourthRoot}^4 = {fourthRadicand}."
            );

            sol.AddStep(
                "Складываем результаты",
                null,
                $"{cubeBase} + {fourthRoot} = {answer}",
                "Получаем итоговое значение выражения."
            );

            return sol;
        }

        private static StructuredSolution BuildRadicalsNExtractMultiplier(
            Dictionary<string, object> p,
            string difficulty)
        {
            int aVal = GetIntParam(p, "aVal");
            int a4 = GetIntParam(p, "a4");
            int bRad = GetIntParam(p, "bRad");
            int totalInner = GetIntParam(p, "totalInner");

            string answer = $"{aVal}\\sqrt[4]{{{bRad}}}";

            var sol = new StructuredSolution
            {
                TemplateId = "radicals-n-extract-multiplier",
                MethodName = "Вынесение множителя из-под корня четвёртой степени",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Выделяем полный четвёртый степень",
                null,
                $"\\sqrt[4]{{{totalInner}}} = \\sqrt[4]{{{a4} \\cdot {bRad}}}",
                "Разлагаем подкоренное выражение на полный четвёртый степень и оставшийся множитель."
            );

            sol.AddStep(
                "Представляем a4 как четвёртую степень",
                null,
                $"{a4} = {aVal}^4",
                $"Число {a4} является четвёртой степенью числа {aVal}."
            );

            sol.AddStep(
                "Выносим множитель из-под корня",
                null,
                $"\\sqrt[4]{{{aVal}^4 \\cdot {bRad}}} = {answer}",
                "Четвёртый корень из полного четвёртого степени даёт соответствующий множитель."
            );

            return sol;
        }

        private static StructuredSolution BuildVolumesCylinderDirect(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r = GetIntParam(p, "r");
            int h = GetIntParam(p, "h");

            int answer = r * r * h;

            var sol = new StructuredSolution
            {
                TemplateId = "volumes-cylinder-direct",
                MethodName = "Объём цилиндра",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Записываем формулу объёма цилиндра",
                "V = \\pi r^2h",
                $"V = \\pi \\cdot {r}^2 \\cdot {h}",
                "Объём цилиндра равен произведению площади основания на высоту."
            );

            sol.AddStep(
                "Вычисляем коэффициент при π",
                null,
                $"V = {answer}\\pi",
                "Вычисляем произведение r²h."
            );

            sol.AddStep(
                "Записываем требуемый ответ",
                null,
                $"\\frac{{V}}{{\\pi}} = {answer}",
                "По условию в ответе требуется значение V/π."
            );

            return sol;
        }

        private static StructuredSolution BuildVolumesConeVolume(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r = GetIntParam(p, "r");
            int h = GetIntParam(p, "h");

            int answer = (r * r * h) / 3;

            var sol = new StructuredSolution
            {
                TemplateId = "volumes-cone-volume",
                MethodName = "Объём конуса",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Записываем формулу объёма конуса",
                "V = \\frac13\\pi r^2h",
                $"V = \\frac13\\pi \\cdot {r}^2 \\cdot {h}",
                "Объём конуса равен одной трети произведения площади основания на высоту."
            );

            sol.AddStep(
                "Вычисляем коэффициент при π",
                null,
                $"V = {answer}\\pi",
                "Вычисляем значение r²h/3."
            );

            sol.AddStep(
                "Записываем требуемый ответ",
                null,
                $"\\frac{{V}}{{\\pi}} = {answer}",
                "По условию в ответе требуется коэффициент при π."
            );

            return sol;
        }

        private static StructuredSolution BuildVolumesSphereSurface(
            Dictionary<string, object> p,
            string difficulty)
        {
            int r = GetIntParam(p, "R");

            int answer = 4 * r * r;

            var sol = new StructuredSolution
            {
                TemplateId = "volumes-sphere-surface",
                MethodName = "Площадь поверхности сферы",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Записываем формулу площади поверхности сферы",
                "S = 4\\pi R^2",
                $"S = 4\\pi \\cdot {r}^2",
                "Площадь поверхности сферы вычисляется по формуле 4πR²."
            );

            sol.AddStep(
                "Вычисляем коэффициент при π",
                null,
                $"S = {answer}\\pi",
                "Находим значение 4R²."
            );

            sol.AddStep(
                "Записываем требуемый ответ",
                null,
                $"\\frac{{S}}{{\\pi}} = {answer}",
                "По условию требуется значение S/π."
            );

            return sol;
        }

        private static StructuredSolution BuildVectorsSpacePointsDistance(
            Dictionary<string, object> p,
            string difficulty)
        {
            int xa = GetIntParam(p, "XA");
            int ya = GetIntParam(p, "YA");
            int za = GetIntParam(p, "ZA");
            int xb = GetIntParam(p, "XB");
            int yb = GetIntParam(p, "YB");
            int zb = GetIntParam(p, "ZB");

            int dx = xb - xa;
            int dy = yb - ya;
            int dz = zb - za;

            int squared = dx * dx + dy * dy + dz * dz;
            int answer = (int)Math.Round(Math.Sqrt(squared));

            var sol = new StructuredSolution
            {
                TemplateId = "vectors-space-points-distance",
                MethodName = "Расстояние между точками в пространстве",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Находим разности координат",
                null,
                $"\\Delta x = {xb} - ({xa}) = {dx},\\quad " +
                $"\\Delta y = {yb} - ({ya}) = {dy},\\quad " +
                $"\\Delta z = {zb} - ({za}) = {dz}",
                "Находим координаты вектора AB."
            );

            sol.AddStep(
                "Применяем формулу расстояния",
                "AB = \\sqrt{(x_2-x_1)^2+(y_2-y_1)^2+(z_2-z_1)^2}",
                $"AB = \\sqrt{{{dx}^2 + {dy}^2 + {dz}^2}}",
                "Расстояние между двумя точками в пространстве равно длине соединяющего их вектора."
            );

            sol.AddStep(
                "Вычисляем расстояние",
                null,
                $"AB = \\sqrt{{{squared}}} = {answer}",
                "Извлекаем квадратный корень."
            );

            return sol;
        }

        private static StructuredSolution BuildVectorsSpaceLength(
            Dictionary<string, object> p,
            string difficulty)
        {
            int x = GetIntParam(p, "x");
            int y = GetIntParam(p, "y");
            int z = GetIntParam(p, "z");

            int squared = x * x + y * y + z * z;
            int answer = (int)Math.Round(Math.Sqrt(squared));

            var sol = new StructuredSolution
            {
                TemplateId = "vectors-space-length",
                MethodName = "Длина вектора в пространстве",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Записываем формулу длины вектора",
                "|\\vec{a}| = \\sqrt{x^2+y^2+z^2}",
                $"|\\vec{{a}}| = \\sqrt{{{x}^2 + {y}^2 + {z}^2}}",
                "Длина пространственного вектора вычисляется по теореме Пифагора в трёхмерном случае."
            );

            sol.AddStep(
                "Вычисляем сумму квадратов",
                null,
                $"{x}^2 + {y}^2 + {z}^2 = {squared}",
                "Находим сумму квадратов координат."
            );

            sol.AddStep(
                "Извлекаем квадратный корень",
                null,
                $"|\\vec{{a}}| = \\sqrt{{{squared}}} = {answer}",
                "Получаем длину вектора."
            );

            return sol;
        }

        private static StructuredSolution BuildVectorsSpaceDotProduct(
            Dictionary<string, object> p,
            string difficulty)
        {
            int x1 = GetIntParam(p, "X1");
            int y1 = GetIntParam(p, "Y1");
            int z1 = GetIntParam(p, "Z1");

            int x2 = GetIntParam(p, "X2");
            int y2 = GetIntParam(p, "Y2");
            int z2 = GetIntParam(p, "Z2");

            int xy = x1 * x2;
            int yy = y1 * y2;
            int zz = z1 * z2;
            int answer = xy + yy + zz;

            var sol = new StructuredSolution
            {
                TemplateId = "vectors-space-dot-product",
                MethodName = "Скалярное произведение пространственных векторов",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Записываем формулу скалярного произведения",
                "\\vec{a}\\cdot\\vec{b}=x_1x_2+y_1y_2+z_1z_2",
                $"\\vec{{a}}\\cdot\\vec{{b}} = " +
                $"({x1})({x2}) + ({y1})({y2}) + ({z1})({z2})",
                "Скалярное произведение равно сумме произведений соответствующих координат."
            );

            sol.AddStep(
                "Вычисляем отдельные произведения",
                null,
                $"{xy} + {yy} + {zz}",
                "Перемножаем соответствующие координаты."
            );

            sol.AddStep(
                "Получаем результат",
                null,
                $"{xy} + {yy} + {zz} = {answer}",
                "Складываем три полученных произведения."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Геометрия: прямоугольник, квадрат
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildGeomRectAreaDirect(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int width = Convert.ToInt32(parameters["w"]);
            int height = Convert.ToInt32(parameters["h"]);
            int answerValue = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "geom-rect-area-direct",
                MethodName = "Нахождение площади прямоугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = answerValue.ToString(),
                FinalAnswerPlain = answerValue.ToString()
            };

            sol.AddStep(
                "Запись формулы площади",
                "S = a \\cdot b",
                $"S = {width} \\cdot {height}"
            );

            sol.AddStep(
                "Подстановка значений",
                $"{width} \\cdot {height}",
                $"{width} \\cdot {height} = {answerValue}"
            );

            sol.AddStep(
                "Ответ",
                $"S = {answerValue}",
                $"Площадь прямоугольника равна {answerValue} см^2."
            );

            return sol;
        }

        public static StructuredSolution BuildGeomRectAreaViaPerimeter(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int length = Convert.ToInt32(parameters["a"]);
            int width = Convert.ToInt32(parameters["b"]);
            int perimeter = Convert.ToInt32(parameters["P"]);
            int answerValue = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "geom-rect-area-via-perimeter",
                MethodName = "Нахождение площади прямоугольника по периметру и стороне",
                Difficulty = difficulty,
                FinalAnswerLatex = answerValue.ToString(),
                FinalAnswerPlain = answerValue.ToString()
            };

            sol.AddStep(
                "Запись формулы периметра",
                "P = 2(a + b)",
                $"P = 2({length} + b) = {perimeter}"
            );

            sol.AddStep(
                "Нахождение второй стороны",
                $"b = \\frac{{P}}{{2}} - a",
                $"b = \\frac{{{perimeter}}}{{2}} - {length} = {width}"
            );

            sol.AddStep(
                "Нахождение площади",
                "S = a \\cdot b",
                $"S = {length} \\cdot {width} = {answerValue}"
            );

            sol.AddStep(
                "Ответ",
                $"S = {answerValue}",
                $"Площадь прямоугольника равна {answerValue} см^2."
            );

            return sol;
        }

        public static StructuredSolution BuildGeomRectSquareEqualArea(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int square = Convert.ToInt32(parameters["square"]);
            int width = Convert.ToInt32(parameters["width"]);
            int area = Convert.ToInt32(parameters["area"]);
            int rectLength = Convert.ToInt32(parameters["rectLength"]);
            int squarePerimeter = Convert.ToInt32(parameters["pSquare"]);
            int rectanglePerimeter = Convert.ToInt32(parameters["pRect"]);
            int answerValue = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "geom-rect-square-equal-area",
                MethodName = "Сравнение периметров квадрата и прямоугольника при равных площадях",
                Difficulty = difficulty,
                FinalAnswerLatex = answerValue.ToString(),
                FinalAnswerPlain = answerValue.ToString()
            };

            sol.AddStep(
                "Нахождение площади квадрата",
                "S = a^2",
                $"S = {square}^2 = {area}"
            );

            sol.AddStep(
                "Нахождение второй стороны прямоугольника",
                "b = \\frac{S}{a}",
                $"b = \\frac{{{area}}}{{{width}}} = {rectLength}"
            );

            sol.AddStep(
                "Нахождение периметра квадрата",
                "P_1 = 4a",
                $"P_1 = 4 \\cdot {square} = {squarePerimeter}"
            );

            sol.AddStep(
                "Нахождение периметра прямоугольника",
                "P_2 = 2(a + b)",
                $"P_2 = 2({width} + {rectLength}) = {rectanglePerimeter}"
            );

            sol.AddStep(
                "Нахождение разности периметров",
                "P_2 - P_1",
                $"{rectanglePerimeter} - {squarePerimeter} = {answerValue}"
            );

            sol.AddStep(
                "Ответ",
                $"\\Delta P = {answerValue}",
                $"Периметр прямоугольника больше на {answerValue} см."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Координатная плоскость
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildCoordPlaneRectArea(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int x1 = Convert.ToInt32(parameters["x1"]);
            int x2 = Convert.ToInt32(parameters["x2"]);
            int y1 = Convert.ToInt32(parameters["y1"]);
            int y2 = Convert.ToInt32(parameters["y2"]);
            int width = Convert.ToInt32(parameters["width"]);
            int height = Convert.ToInt32(parameters["height"]);
            int answerValue = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "coord-plane-rect-area",
                MethodName = "Нахождение площади прямоугольника на координатной плоскости",
                Difficulty = difficulty,
                FinalAnswerLatex = answerValue.ToString(),
                FinalAnswerPlain = answerValue.ToString()
            };

            sol.AddStep(
                "Нахождение длины стороны AB",
                "AB = |x_2 - x_1|",
                $"AB = |{x2} - ({x1})| = {width}"
            );

            sol.AddStep(
                "Нахождение длины стороны BC",
                "BC = |y_2 - y_1|",
                $"BC = |{y2} - ({y1})| = {height}"
            );

            sol.AddStep(
                "Нахождение площади прямоугольника",
                "S = AB \\cdot BC",
                $"S = {width} \\cdot {height} = {answerValue}"
            );

            sol.AddStep(
                "Ответ",
                $"S = {answerValue}",
                $"Площадь прямоугольника равна {answerValue}."
            );

            return sol;
        }

        public static StructuredSolution BuildCoordPlaneMidpoint(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int x1 = Convert.ToInt32(parameters["x1"]);
            int x2 = Convert.ToInt32(parameters["x2"]);
            int y1 = Convert.ToInt32(parameters["y1"]);
            int y2 = Convert.ToInt32(parameters["y2"]);

            int xc = Convert.ToInt32(parameters["xc"]);
            int yc = Convert.ToInt32(parameters["yc"]);

            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "coord-plane-midpoint",
                MethodName = "Нахождение координат середины отрезка",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Нахождение координаты x середины",
                "x_c = \\frac{x_1 + x_2}{2}",
                $"x_c = \\frac{{{x1} + ({x2})}}{{2}} = {xc}"
            );

            sol.AddStep(
                "Нахождение координаты y середины",
                "y_c = \\frac{y_1 + y_2}{2}",
                $"y_c = \\frac{{{y1} + ({y2})}}{{2}} = {yc}"
            );

            sol.AddStep(
                "Запись координат середины",
                "C(x_c; y_c)",
                $"C({xc}; {yc})"
            );

            sol.AddStep(
                "Ответ",
                $"({xc}; {yc})",
                $"Середина отрезка имеет координаты ({xc}; {yc})."
            );

            return sol;
        }

        public static StructuredSolution BuildCoordPlaneQuadrantLookup(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int x = Convert.ToInt32(parameters["x"]);
            int y = Convert.ToInt32(parameters["y"]);
            int quadrant = Convert.ToInt32(parameters["qNum"]);
            string quadrantRoman = parameters.ContainsKey("quadrant")
                ? parameters["quadrant"].ToString()
                : parameters.ContainsKey("desc")
                    ? parameters["desc"].ToString()
                    : quadrant.ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "coord-plane-quadrant-lookup",
                MethodName = "Определение координатной четверти по знакам координат",
                Difficulty = difficulty,
                FinalAnswerLatex = quadrant.ToString(),
                FinalAnswerPlain = quadrant.ToString()
            };

            sol.AddStep(
                "Определение знаков координат",
                $"x = {x}, y = {y}",
                $"Координата x имеет знак {(x > 0 ? "плюс" : "минус")}, координата y имеет знак {(y > 0 ? "плюс" : "минус")}."
            );

            sol.AddStep(
                "Определение четверти",
                "I: (+,+), II: (-,+), III: (-,-), IV: (+,-)",
                $"Точка с координатами ({x}; {y}) находится в {quadrantRoman} четверти."
            );

            sol.AddStep(
                "Ответ",
                quadrant.ToString(),
                $"Номер координатной четверти: {quadrant}."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Пропорциональное деление
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildPropDivTwoPartsDirect(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int unit = Convert.ToInt32(parameters["unit"]);
            int sum = Convert.ToInt32(parameters["sum"]);
            int smaller = Convert.ToInt32(parameters["smaller"]);

            var sol = new StructuredSolution
            {
                TemplateId = "prop-div-two-parts-direct",
                MethodName = "Пропорциональное деление на две части",
                Difficulty = difficulty,
                FinalAnswerLatex = smaller.ToString(),
                FinalAnswerPlain = smaller.ToString()
            };

            sol.AddStep(
                "Определение общего количества частей",
                "a + b",
                $"{a} + {b} = {a + b}"
            );

            sol.AddStep(
                "Нахождение одной части",
                "\\frac{S}{a+b}",
                $"{sum} : ({a} + {b}) = {unit}"
            );

            sol.AddStep(
                "Нахождение меньшей части",
                "\\min(a,b) \\cdot unit",
                $"{Math.Min(a, b)} \\cdot {unit} = {smaller}"
            );

            sol.AddStep(
                "Ответ",
                smaller.ToString(),
                $"Меньшая часть равна {smaller}."
            );

            return sol;
        }

        public static StructuredSolution BuildPropDivThreeParts(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int p1 = Convert.ToInt32(parameters["p1"]);
            int p2 = Convert.ToInt32(parameters["p2"]);
            int p3 = Convert.ToInt32(parameters["p3"]);
            int total = Convert.ToInt32(parameters["total"]);
            int step = Convert.ToInt32(parameters["step"]);
            int largest = Convert.ToInt32(parameters["largest"]);

            var sol = new StructuredSolution
            {
                TemplateId = "prop-div-three-parts",
                MethodName = "Пропорциональное деление на три части",
                Difficulty = difficulty,
                FinalAnswerLatex = largest.ToString(),
                FinalAnswerPlain = largest.ToString()
            };

            sol.AddStep(
                "Определение общего количества частей",
                "p_1 + p_2 + p_3",
                $"{p1} + {p2} + {p3} = {p1 + p2 + p3}"
            );

            sol.AddStep(
                "Нахождение одной части",
                "\\frac{S}{p_1+p_2+p_3}",
                $"{total} : {p1 + p2 + p3} = {step}"
            );

            sol.AddStep(
                "Нахождение наибольшей части",
                "p_3 \\cdot step",
                $"{p3} \\cdot {step} = {largest}"
            );

            sol.AddStep(
                "Ответ",
                largest.ToString(),
                $"Наибольшая часть равна {largest}."
            );

            return sol;
        }

        public static StructuredSolution BuildPropDivDifferenceGiven(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int m = Convert.ToInt32(parameters["m"]);
            int n = Convert.ToInt32(parameters["n"]);
            int part = Convert.ToInt32(parameters["part"]);
            int diffVal = Convert.ToInt32(parameters["diffVal"]);
            int cement = Convert.ToInt32(parameters["cement"]);

            var sol = new StructuredSolution
            {
                TemplateId = "prop-div-difference-given",
                MethodName = "Пропорциональное деление по заданной разности",
                Difficulty = difficulty,
                FinalAnswerLatex = cement.ToString(),
                FinalAnswerPlain = cement.ToString()
            };

            sol.AddStep(
                "Нахождение разности частей",
                "n - m",
                $"{n} - {m} = {n - m}"
            );

            sol.AddStep(
                "Нахождение массы одной части",
                "\\frac{\\Delta m}{n-m}",
                $"{diffVal} : {n - m} = {part}"
            );

            sol.AddStep(
                "Нахождение массы цемента",
                "n \\cdot part",
                $"{n} \\cdot {part} = {cement}"
            );

            sol.AddStep(
                "Ответ",
                cement.ToString(),
                $"Масса цемента равна {cement} кг."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Касательные к окружности
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildTangentSegmentsEqual(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int tangentL = Convert.ToInt32(parameters["tangentL"]);

            var sol = new StructuredSolution
            {
                TemplateId = "tangent-segments-equal",
                MethodName = "Равенство касательных, проведенных из одной точки",
                Difficulty = difficulty,
                FinalAnswerLatex = tangentL.ToString(),
                FinalAnswerPlain = tangentL.ToString()
            };

            sol.AddStep(
                "Использование свойства касательных",
                "MA = MB",
                $"MA = {tangentL}"
            );

            sol.AddStep(
                "Нахождение второго отрезка",
                "MB = MA",
                $"MB = {tangentL}"
            );

            sol.AddStep(
                "Ответ",
                tangentL.ToString(),
                $"Длина MB равна {tangentL} см."
            );

            return sol;
        }

        public static StructuredSolution BuildCircleTangentPythagoras(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int radius = Convert.ToInt32(parameters["R"]);
            int tangent = Convert.ToInt32(parameters["Tangent"]);
            int distance = Convert.ToInt32(parameters["Distance"]);

            var sol = new StructuredSolution
            {
                TemplateId = "geom07-circle-tangent-pythagoras",
                MethodName = "Теорема Пифагора для радиуса и касательной",
                Difficulty = difficulty,
                FinalAnswerLatex = distance.ToString(),
                FinalAnswerPlain = distance.ToString()
            };

            sol.AddStep(
                "Построение прямоугольного треугольника",
                "OA \\perp AB",
                $"OA = {radius}, \\quad AB = {tangent}"
            );

            sol.AddStep(
                "Применение теоремы Пифагора",
                "OB = \\sqrt{OA^2 + AB^2}",
                $"OB = \\sqrt{{{radius}^2 + {tangent}^2}}"
            );

            sol.AddStep(
                "Вычисление",
                $"OB = {distance}",
                $"OB = {distance}"
            );

            sol.AddStep(
                "Ответ",
                distance.ToString(),
                $"Расстояние OB равно {distance} см."
            );

            return sol;
        }

        public static StructuredSolution BuildTangentAngleSixtyDegrees(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int radius = Convert.ToInt32(parameters["r"]);
            int distance = Convert.ToInt32(parameters["dist"]);

            var sol = new StructuredSolution
            {
                TemplateId = "tangent-angle-sixty-degrees",
                MethodName = "Расстояние от точки до центра по углу между касательными",
                Difficulty = difficulty,
                FinalAnswerLatex = distance.ToString(),
                FinalAnswerPlain = distance.ToString()
            };

            sol.AddStep(
                "Нахождение половины угла между касательными",
                "\\frac{60^\\circ}{2}",
                "\\frac{60^\\circ}{2} = 30^\\circ"
            );

            sol.AddStep(
                "Использование свойства прямоугольного треугольника",
                "R = \\frac{MO}{2}",
                $"MO = 2R = 2 \\cdot {radius}"
            );

            sol.AddStep(
                "Вычисление расстояния",
                "MO = 2R",
                $"MO = 2 \\cdot {radius} = {distance}"
            );

            sol.AddStep(
                "Ответ",
                distance.ToString(),
                $"Расстояние от точки M до центра равно {distance} см."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Площади через синус, формула Герона
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildTriangleAreaViaSine(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int area = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "triangle-area-via-sine",
                MethodName = "Нахождение площади треугольника по двум сторонам и углу между ними",
                Difficulty = difficulty,
                FinalAnswerLatex = area.ToString(),
                FinalAnswerPlain = area.ToString()
            };

            sol.AddStep(
                "Запись формулы площади",
                "S = \\frac{1}{2}ab\\sin\\alpha",
                $"S = \\frac{{1}}{{2}} \\cdot {a} \\cdot {b} \\cdot \\sin 30^\\circ"
            );

            sol.AddStep(
                "Использование значения синуса",
                "\\sin 30^\\circ = \\frac{1}{2}",
                $"S = \\frac{{1}}{{2}} \\cdot {a} \\cdot {b} \\cdot \\frac{{1}}{{2}}"
            );

            sol.AddStep(
                "Вычисление площади",
                "S",
                $"S = {area}"
            );

            sol.AddStep(
                "Ответ",
                area.ToString(),
                $"Площадь треугольника равна {area} см^2."
            );

            return sol;
        }

        public static StructuredSolution BuildAreaParallelogramViaSine(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int area = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "area-parallelogram-via-sine",
                MethodName = "Нахождение площади параллелограмма по двум сторонам и углу",
                Difficulty = difficulty,
                FinalAnswerLatex = area.ToString(),
                FinalAnswerPlain = area.ToString()
            };

            sol.AddStep(
                "Запись формулы площади",
                "S = ab\\sin\\alpha",
                $"S = {a} \\cdot {b} \\cdot \\sin 30^\\circ"
            );

            sol.AddStep(
                "Использование значения синуса",
                "\\sin 30^\\circ = \\frac{1}{2}",
                $"S = {a} \\cdot {b} \\cdot \\frac{{1}}{{2}}"
            );

            sol.AddStep(
                "Вычисление площади",
                "S",
                $"S = {area}"
            );

            sol.AddStep(
                "Ответ",
                area.ToString(),
                $"Площадь параллелограмма равна {area} см^2."
            );

            return sol;
        }

        public static StructuredSolution BuildAreaHeronFormula(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int A = Convert.ToInt32(parameters["A"]);
            int B = Convert.ToInt32(parameters["B"]);
            int C = Convert.ToInt32(parameters["C"]);
            int p = Convert.ToInt32(parameters["P"]);
            int area = Convert.ToInt32(parameters["Area"]);

            int expression = p * (p - A) * (p - B) * (p - C);

            var sol = new StructuredSolution
            {
                TemplateId = "area-heron-formula",
                MethodName = "Формула Герона",
                Difficulty = difficulty,
                FinalAnswerLatex = area.ToString(),
                FinalAnswerPlain = area.ToString()
            };

            sol.AddStep(
                "Нахождение полупериметра",
                "p = \\frac{a+b+c}{2}",
                $"p = \\frac{{{A}+{B}+{C}}}{{2}} = {p}"
            );

            sol.AddStep(
                "Запись формулы Герона",
                "S = \\sqrt{p(p-a)(p-b)(p-c)}",
                $"S = \\sqrt{{{p}({p}-{A})({p}-{B})({p}-{C})}}"
            );

            sol.AddStep(
                "Вычисление подкоренного выражения",
                "p(p-a)(p-b)(p-c)",
                $"p(p-a)(p-b)(p-c) = {expression}"
            );

            sol.AddStep(
                "Нахождение площади",
                "S = \\sqrt{expression}",
                $"S = {area}"
            );

            sol.AddStep(
                "Ответ",
                area.ToString(),
                $"Площадь треугольника равна {area} см^2."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Правильные многоугольники
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildRegularHexagonPerimeter(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int radius = Convert.ToInt32(parameters["rBase"]);
            int perimeter = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "regular-hexagon-perimeter",
                MethodName = "Периметр правильного шестиугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = perimeter.ToString(),
                FinalAnswerPlain = perimeter.ToString()
            };

            sol.AddStep(
                "Определение стороны шестиугольника",
                "a = R",
                $"a = {radius}"
            );

            sol.AddStep(
                "Использование формулы периметра",
                "P = 6a",
                $"P = 6 \\cdot {radius}"
            );

            sol.AddStep(
                "Вычисление периметра",
                "P",
                $"P = {perimeter}"
            );

            sol.AddStep(
                "Ответ",
                perimeter.ToString(),
                $"Периметр равен {perimeter} см."
            );

            return sol;
        }

        public static StructuredSolution BuildRegularPolygonInteriorAngle(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int n = Convert.ToInt32(parameters["n"]);
            int angle = Convert.ToInt32(parameters["angle"]);

            var sol = new StructuredSolution
            {
                TemplateId = "regular-polygon-interior-angle",
                MethodName = "Нахождение внутреннего угла правильного многоугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = angle.ToString(),
                FinalAnswerPlain = angle.ToString()
            };

            sol.AddStep(
                "Запись формулы",
                "\\beta = \\frac{180^\\circ(n-2)}{n}",
                $"\\beta = \\frac{{180^\\circ({n}-2)}}{{{n}}}"
            );

            sol.AddStep(
                "Подстановка значения n",
                "\\beta",
                $"\\beta = {angle}^\\circ"
            );

            sol.AddStep(
                "Ответ",
                angle.ToString(),
                $"Внутренний угол равен {angle}^\\circ."
            );

            return sol;
        }

        public static StructuredSolution BuildRegularTriangleSideCircumradius(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int radius = Convert.ToInt32(parameters["R"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "regular-triangle-side-circumradius",
                MethodName = "Радиус описанной окружности правильного треугольника",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Связь стороны с радиусом",
                "a = R\\sqrt{3}",
                $"a = {radius}\\sqrt{{3}}"
            );

            sol.AddStep(
                "Нахождение требуемого выражения",
                "\\frac{a}{\\sqrt{3}}",
                $"\\frac{{{radius}\\sqrt{{3}}}}{{\\sqrt{{3}}}} = {radius}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Искомое значение равно {answer}."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Рациональные степени
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildRationalPowersSingleEval(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int b = Convert.ToInt32(parameters["b"]);
            string power = parameters["p"].ToString();
            string basePower = parameters["basePow"].ToString();
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rational-powers-single-eval",
                MethodName = "Вычисление степени с рациональным показателем",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Представление числа как степени",
                $" {b} = {basePower}",
                $"{b} = {basePower}"
            );

            sol.AddStep(
                "Применение свойства степени",
                " (a^m)^n = a^{mn}",
                $"({basePower})^{{{power}}}"
            );

            sol.AddStep(
                "Вычисление",
                "a^{mn}",
                $"Результат = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildRationalPowersSum(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int b1 = Convert.ToInt32(parameters["b1"]);
            string p1 = parameters["p1"].ToString();
            int v1 = Convert.ToInt32(parameters["v1"]);

            int b2 = Convert.ToInt32(parameters["b2"]);
            string p2 = parameters["p2"].ToString();
            int v2 = Convert.ToInt32(parameters["v2"]);

            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rational-powers-sum",
                MethodName = "Вычисление суммы степеней с рациональными показателями",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Вычисление первой степени",
                $"{b1}^{{{p1}}}",
                $"{b1}^{{{p1}}} = {v1}"
            );

            sol.AddStep(
                "Вычисление второй степени",
                $"{b2}^{{{p2}}}",
                $"{b2}^{{{p2}}} = {v2}"
            );

            sol.AddStep(
                "Сложение результатов",
                $"{v1} + {v2}",
                $"{v1} + {v2} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildRationalPowersNegativeFractional(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int b = Convert.ToInt32(parameters["b"]);
            string power = parameters["p"].ToString();
            string basePower = parameters["basePow"].ToString();
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "rational-powers-negative-fractional",
                MethodName = "Вычисление степени с отрицательным дробным показателем",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Представление основания как степени",
                $"{b} = {basePower}",
                $"{b} = {basePower}"
            );

            sol.AddStep(
                "Применение свойства дробной степени",
                "a^{-m/n} = \\frac{1}{a^{m/n}}",
                $"({basePower})^{{{power}}}"
            );

            sol.AddStep(
                "Учет отрицательного показателя",
                "a^{-r} = \\frac{1}{a^r}",
                $"Результат = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Перпендикуляр и проекция
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildPerpProjectionDefinition(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "perp-projection-definition",
                MethodName = "Определение проекции наклонной",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Определение",
                "SA \\perp \\alpha",
                "Перпендикуляр и наклонная имеют основания на плоскости."
            );

            sol.AddStep(
                "Определение искомого отрезка",
                "AB",
                "Отрезок между основаниями перпендикуляра и наклонной называется проекцией наклонной."
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildPerpProjectileLengthMedium(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int h = Convert.ToInt32(parameters["H"]);
            int l = Convert.ToInt32(parameters["L"]);
            int d = Convert.ToInt32(parameters["D"]);

            var sol = new StructuredSolution
            {
                TemplateId = "perp-projectile-length-medium",
                MethodName = "Нахождение проекции наклонной по теореме Пифагора",
                Difficulty = difficulty,
                FinalAnswerLatex = d.ToString(),
                FinalAnswerPlain = d.ToString()
            };

            sol.AddStep(
                "Запись теоремы Пифагора",
                "h^2 + d^2 = l^2",
                $"{h}^2 + d^2 = {l}^2"
            );

            sol.AddStep(
                "Выражение проекции",
                "d = \\sqrt{l^2-h^2}",
                $"d = \\sqrt{{{l}^2-{h}^2}}"
            );

            sol.AddStep(
                "Вычисление",
                "d",
                $"d = {d}"
            );

            sol.AddStep(
                "Ответ",
                d.ToString(),
                $"Длина проекции равна {d} см."
            );

            return sol;
        }

        public static StructuredSolution BuildPerpTtpSquareDistance(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int h = Convert.ToInt32(parameters["H"]);
            int a = Convert.ToInt32(parameters["A"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "perp-ttp-square-distance",
                MethodName = "Применение теоремы о трех перпендикулярах и теоремы Пифагора",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Построение прямоугольного треугольника",
                "AK \\perp AB",
                $"AK = {h}, AB = {a}"
            );

            sol.AddStep(
                "Применение теоремы Пифагора",
                "KB = \\sqrt{AK^2+AB^2}",
                $"KB = \\sqrt{{{h}^2+{a}^2}}"
            );

            sol.AddStep(
                "Вычисление",
                "KB",
                $"KB = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Искомое расстояние равно {answer} см."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Многогранники
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildPolyhedraParallelepipedDiagonal(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["A"]);
            int b = Convert.ToInt32(parameters["B"]);
            int c = Convert.ToInt32(parameters["C"]);
            string diagonal = parameters["answer"].ToString();

            int sum = a * a + b * b + c * c;

            var sol = new StructuredSolution
            {
                TemplateId = "polyhedra-parallelepiped-diagonal",
                MethodName = "Диагональ прямоугольного параллелепипеда",
                Difficulty = difficulty,
                FinalAnswerLatex = diagonal,
                FinalAnswerPlain = diagonal
            };

            sol.AddStep(
                "Запись формулы диагонали",
                "d = \\sqrt{a^2+b^2+c^2}",
                $"d = \\sqrt{{{a}^2+{b}^2+{c}^2}}"
            );

            sol.AddStep(
                "Вычисление подкоренного выражения",
                "a^2+b^2+c^2",
                $"a^2+b^2+c^2 = {sum}"
            );

            sol.AddStep(
                "Нахождение диагонали",
                "d",
                $"d = {diagonal}"
            );

            sol.AddStep(
                "Ответ",
                diagonal,
                $"Диагональ равна {diagonal} см."
            );

            return sol;
        }

        public static StructuredSolution BuildPolyhedraPrismLateralSurface(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int side = Convert.ToInt32(parameters["aSide"]);
            int height = Convert.ToInt32(parameters["h"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "polyhedra-prism-lateral-surface",
                MethodName = "Площадь боковой поверхности правильной четырехугольной призмы",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Нахождение периметра основания",
                "P = 4a",
                $"P = 4 \\cdot {side} = {4 * side}"
            );

            sol.AddStep(
                "Запись формулы боковой поверхности",
                "S_{бок} = P_{осн} \\cdot h",
                $"S_{{бок}} = {4 * side} \\cdot {height}"
            );

            sol.AddStep(
                "Вычисление",
                "S_{бок}",
                $"S_{{бок}} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Площадь боковой поверхности равна {answer} см^2."
            );

            return sol;
        }

        public static StructuredSolution BuildPolyhedraPrismRightTriangleVolume(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int h = Convert.ToInt32(parameters["h"]);
            int baseArea = Convert.ToInt32(parameters["sBase"]);
            int volume = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "polyhedra-prism-right-triangle-volume",
                MethodName = "Объем прямой призмы с прямоугольным треугольником в основании",
                Difficulty = difficulty,
                FinalAnswerLatex = volume.ToString(),
                FinalAnswerPlain = volume.ToString()
            };

            sol.AddStep(
                "Нахождение площади основания",
                "S_{осн} = \\frac{1}{2}ab",
                $"S_{{осн}} = \\frac{{1}}{{2}} \\cdot {a} \\cdot {b} = {baseArea}"
            );

            sol.AddStep(
                "Запись формулы объема",
                "V = S_{осн}h",
                $"V = {baseArea} \\cdot {h}"
            );

            sol.AddStep(
                "Вычисление объема",
                "V",
                $"V = {volume}"
            );

            sol.AddStep(
                "Ответ",
                volume.ToString(),
                $"Объем призмы равен {volume} см^3."
            );

            return sol;
        }

        // ----------------------------------------------------------------------
        // Натуральные числа, порядок действий, округление, рациональные числа,
        // смешанные дроби
        // ----------------------------------------------------------------------

        public static StructuredSolution BuildNatOpsReverseGuess(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int sub = Convert.ToInt32(parameters["sub"]);
            int div = Convert.ToInt32(parameters["div"]);
            int add = Convert.ToInt32(parameters["add"]);
            int mult = Convert.ToInt32(parameters["mult"]);
            int step2 = Convert.ToInt32(parameters["step2"]);
            int finalRes = Convert.ToInt32(parameters["finalRes"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "nat-ops-reverse-guess",
                MethodName = "Решение задачи обратными действиями",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Обратное действие: деление",
                $"{finalRes} : {mult}",
                $"{finalRes} : {mult} = {finalRes / mult}"
            );

            sol.AddStep(
                "Обратное действие: вычитание",
                $"{finalRes / mult} - {add}",
                $"{finalRes / mult} - {add} = {step2}"
            );

            sol.AddStep(
                "Обратное действие: умножение",
                $"{step2} \\cdot {div}",
                $"{step2} \\cdot {div} = {step2 * div}"
            );

            sol.AddStep(
                "Обратное действие: сложение",
                $"{step2 * div} + {sub}",
                $"{step2 * div} + {sub} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Задуманное число равно {answer}."
            );

            return sol;
        }

        public static StructuredSolution BuildNatOpsOrderBrackets(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int dividend = Convert.ToInt32(parameters["dividend"]);
            int divisor = Convert.ToInt32(parameters["divisor"]);
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int quotient = Convert.ToInt32(parameters["quotient"]);
            int product = Convert.ToInt32(parameters["product"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "nat-ops-order-brackets",
                MethodName = "Порядок выполнения арифметических действий",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Выполнение деления",
                $"{dividend} : {divisor}",
                $"{dividend} : {divisor} = {quotient}"
            );

            sol.AddStep(
                "Выполнение умножения",
                $"{a} \\cdot {b}",
                $"{a} \\cdot {b} = {product}"
            );

            sol.AddStep(
                "Сложение результатов",
                $"{quotient} + {product}",
                $"{quotient} + {product} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Значение выражения равно {answer}."
            );

            return sol;
        }

        public static StructuredSolution BuildNatOpsAssocAddition(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a1 = Convert.ToInt32(parameters["a1"]);
            int a2 = Convert.ToInt32(parameters["a2"]);
            int mid = Convert.ToInt32(parameters["mid"]);
            int roundSum = Convert.ToInt32(parameters["roundSum"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "nat-ops-assoc-addition",
                MethodName = "Сочетательное свойство сложения",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Группировка слагаемых",
                $"({a1} + {a2}) + {mid}",
                $"({a1} + {a2}) + {mid}"
            );

            sol.AddStep(
                "Получение круглой суммы",
                $"{a1} + {a2}",
                $"{a1} + {a2} = {roundSum}"
            );

            sol.AddStep(
                "Окончательное вычисление",
                $"{roundSum} + {mid}",
                $"{roundSum} + {mid} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Значение выражения равно {answer}."
            );

            return sol;
        }

        public static StructuredSolution BuildNatOpsAssocMultiplication(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int k = Convert.ToInt32(parameters["k"]);
            int partner = Convert.ToInt32(parameters["partner"]);
            int mid = Convert.ToInt32(parameters["mid"]);
            int roundProd = Convert.ToInt32(parameters["roundProd"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "nat-ops-assoc-multiplication",
                MethodName = "Сочетательное свойство умножения",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Группировка множителей",
                $"({k} \\cdot {partner}) \\cdot {mid}",
                $"({k} \\cdot {partner}) \\cdot {mid}"
            );

            sol.AddStep(
                "Получение круглого произведения",
                $"{k} \\cdot {partner}",
                $"{k} \\cdot {partner} = {roundProd}"
            );

            sol.AddStep(
                "Окончательное вычисление",
                $"{roundProd} \\cdot {mid}",
                $"{roundProd} \\cdot {mid} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Значение выражения равно {answer}."
            );

            return sol;
        }

        public static StructuredSolution BuildRoundingReverseBounds(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int targetThousands = Convert.ToInt32(parameters["targetThousands"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rounding-reverse-bounds",
                MethodName = "Обратная задача на округление",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Определение границы округления",
                $"{targetThousands}\\,000 - 500",
                $"{targetThousands * 1000} - 500"
            );

            sol.AddStep(
                "Нахождение наименьшего подходящего числа",
                "N",
                $"N = {answer}"
            );

            sol.AddStep(
                "Проверка округления",
                answer.ToString(),
                $"{answer} \\rightarrow {targetThousands * 1000}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Наименьшее число равно {answer}."
            );

            return sol;
        }

        public static StructuredSolution BuildRoundingCascadeNines(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int number = Convert.ToInt32(parameters["number"]);
            int rounded = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rounding-cascade-nines",
                MethodName = "Округление с переносом через разряд",
                Difficulty = difficulty,
                FinalAnswerLatex = rounded.ToString(),
                FinalAnswerPlain = rounded.ToString()
            };

            sol.AddStep(
                "Анализ цифры в разряде тысяч",
                "9 \\ge 5",
                $"Цифра тысяч в числе {number} равна 9"
            );

            sol.AddStep(
                "Увеличение разряда десятков тысяч",
                "\\text{увеличиваем на }1",
                $"Получаем {rounded}"
            );

            sol.AddStep(
                "Окончательное округление",
                $"{number}",
                $"{number} \\approx {rounded}"
            );

            sol.AddStep(
                "Ответ",
                rounded.ToString(),
                $"Округленное число равно {rounded}."
            );

            return sol;
        }

        public static StructuredSolution BuildRoundingDirectHundreds(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int number = Convert.ToInt32(parameters["number"]);
            int tens = Convert.ToInt32(parameters["tens"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rounding-direct-hundreds",
                MethodName = "Округление до сотен",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Анализ цифры десятков",
                "d",
                $"Цифра десятков равна {tens}"
            );

            sol.AddStep(
                "Определение правила округления",
                "d < 5 \\Rightarrow \\text{не увеличиваем};\\quad d \\ge 5 \\Rightarrow \\text{увеличиваем}",
                tens >= 5
                    ? "Цифра десятков не меньше 5, поэтому сотни увеличиваем на 1."
                    : "Цифра десятков меньше 5, поэтому цифра сотен не меняется."
            );

            sol.AddStep(
                "Результат округления",
                $"{number}",
                $"{number} \\approx {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildRationalOpsModuleAndCube(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int module = Convert.ToInt32(parameters["module"]);
            int cube = Convert.ToInt32(parameters["cube"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rational-ops-module-and-cube",
                MethodName = "Модуль и куб отрицательного числа",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Вычисление модуля",
                $"|-{a}|",
                $"|-{a}| = {module}"
            );

            sol.AddStep(
                "Вычисление куба",
                $"(-{b})^3",
                $"(-{b})^3 = {cube}"
            );

            sol.AddStep(
                "Вычисление разности",
                $"{module} - ({cube})",
                $"{module} - ({cube}) = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildRationalOpsMultDivSigns(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int a = Convert.ToInt32(parameters["a"]);
            int b = Convert.ToInt32(parameters["b"]);
            int c = Convert.ToInt32(parameters["c"]);
            int d = Convert.ToInt32(parameters["d"]);
            int product = Convert.ToInt32(parameters["product"]);
            int quotient = Convert.ToInt32(parameters["quotient"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rational-ops-mult-div-signs",
                MethodName = "Знаки при умножении и делении рациональных чисел",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Вычисление произведения",
                $"(-{a}) \\cdot (-{b})",
                $"(-{a}) \\cdot (-{b}) = {product}"
            );

            sol.AddStep(
                "Вычисление частного",
                $"{c} : (-{d})",
                $"{c} : (-{d}) = {quotient}"
            );

            sol.AddStep(
                "Вычисление выражения",
                $"{product} - ({quotient})",
                $"{product} - ({quotient}) = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildRationalOpsAddNegatives(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            int x1 = Convert.ToInt32(parameters["x1"]);
            int x2 = Convert.ToInt32(parameters["x2"]);
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "rational-ops-add-negatives",
                MethodName = "Сложение отрицательных рациональных чисел",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Раскрытие знаков",
                $"(-{x1}) + (-{x2})",
                $"-( {x1} + {x2} )"
            );

            sol.AddStep(
                "Сложение модулей",
                $"{x1} + {x2}",
                $"{x1} + {x2} = {x1 + x2}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildFractMixedMultiTier(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            string decimalText = parameters["decimalText"].ToString();
            int multiplier = Convert.ToInt32(parameters["multiplier"]);
            string numerator = parameters["numerator"].ToString();
            string denominator = parameters["denominator"].ToString();
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "fract-mixed-multi-tier",
                MethodName = "Многоступенчатые действия с дробями",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Нахождение числителя",
                $"{decimalText} \\cdot {multiplier}",
                $"{decimalText} \\cdot {multiplier} = {numerator}"
            );

            sol.AddStep(
                "Нахождение знаменателя",
                "\\frac{1}{2} + 1",
                $"\\frac{{1}}{{2}} + 1 = {denominator}"
            );

            sol.AddStep(
                "Деление",
                $"\\frac{{{numerator}}}{{{denominator}}}",
                $"\\frac{{{numerator}}}{{{denominator}}} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildFractMixedBracketConvert(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            string decimalText = parameters["decimalText"].ToString();
            int answer = Convert.ToInt32(parameters["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = "fract-mixed-bracket-convert",
                MethodName = "Совместные действия с дробями",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Вычисление выражения в скобках",
                "\\frac{2}{3} + \\frac{4}{3}",
                "\\frac{2}{3} + \\frac{4}{3} = 2"
            );

            sol.AddStep(
                "Умножение десятичной дроби",
                $"{decimalText} \\cdot 2",
                $"{decimalText} \\cdot 2 = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer.ToString(),
                $"Ответ: {answer}"
            );

            return sol;
        }

        public static StructuredSolution BuildFractMixedSimpleAdd(
            Dictionary<string, object> parameters,
            string difficulty = "Средний")
        {
            string decimalText = parameters["decimalText"].ToString();
            string fractionText = parameters["fractionText"].ToString();
            string fractionValue = parameters["fractionValue"].ToString();
            string answer = parameters["answer"].ToString();

            var sol = new StructuredSolution
            {
                TemplateId = "fract-mixed-simple-add",
                MethodName = "Сложение десятичной и обыкновенной дроби",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Преобразование дроби",
                fractionText,
                $"{fractionText} = {fractionValue}"
            );

            sol.AddStep(
                "Сложение",
                $"{decimalText} + {fractionValue}",
                $"{decimalText} + {fractionValue} = {answer}"
            );

            sol.AddStep(
                "Ответ",
                answer,
                $"Ответ: {answer}"
            );

            return sol;
        }

        // ============================================================
        // 100. ТРИГОНОМЕТРИЧЕСКИЕ ФУНКЦИИ
        // ============================================================

        private static StructuredSolution BuildTrigFunctionsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Исследование тригонометрической функции",
                difficulty,
                answer);

            if (templateId == "trig-func-range-sin")
            {
                int a = GetStructuredInt(p, "A");
                int b = GetStructuredInt(p, "B");
                int minVal = GetStructuredInt(p, "minVal");
                int maxVal = GetStructuredInt(p, "maxVal");

                sol.AddStep(
                    "Определяем границы синуса",
                    null,
                    "-1 \\le \\sin x \\le 1",
                    "Для любого действительного x значение синуса находится в пределах от −1 до 1.");

                sol.AddStep(
                    "Умножаем неравенство на положительный коэффициент",
                    null,
                    $"-{a} \\le {a}\\sin x \\le {a}",
                    "Поскольку коэффициент положительный, знаки неравенств сохраняются.");

                sol.AddStep(
                    "Прибавляем постоянное слагаемое",
                    null,
                    $"{minVal} \\le {a}\\sin x + {b} \\le {maxVal}",
                    "Прибавляем b ко всем трём частям двойного неравенства.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Получаем множество значений функции — от минимального до максимального включительно.");

                return sol;
            }

            if (templateId == "trig-func-period-cos")
            {
                int k = GetStructuredInt(p, "k");

                sol.AddStep(
                    "Используем период косинуса",
                    null,
                    "T_{\\cos x}=2\\pi",
                    "Основной период функции cos x равен 2π.");

                sol.AddStep(
                    "Учитываем коэффициент при аргументе",
                    null,
                    $"T=\\frac{{2\\pi}}{{|{k}|}}",
                    "Для функции cos(kx) период уменьшается в |k| раз.");

                sol.AddStep(
                    "Вычисляем период",
                    null,
                    $"T=\\frac{{2\\pi}}{{{k}}}={answer}",
                    "Подставляем значение коэффициента и сокращаем дробь.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем наименьший положительный период.");

                return sol;
            }

            if (templateId == "trig-func-parity")
            {
                string function = GetStructuredParam(p, "function");
                string transformation = GetStructuredParam(p, "transformation");

                sol.AddStep(
                    "Заменяем x на −x",
                    null,
                    $"f(-x) = {transformation}",
                    "Чтобы определить чётность функции, сравниваем f(−x) с f(x) и с −f(x).");

                if (answer == "четная")
                {
                    sol.AddStep(
                        "Сравниваем с исходной функцией",
                        null,
                        "f(-x)=f(x)",
                        $"Полученное выражение совпадает с исходной функцией {function}. Следовательно, функция чётная.");
                }
                else
                {
                    sol.AddStep(
                        "Сравниваем с противоположной функцией",
                        null,
                        "f(-x)=-f(x)",
                        $"Полученное выражение является противоположным исходной функции {function}. Следовательно, функция нечётная.");
                }

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем, является функция чётной или нечётной.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 101. ТРИГОНОМЕТРИЧЕСКИЕ ФОРМУЛЫ
        // ============================================================

        private static StructuredSolution BuildTrigFormulasSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Преобразование тригонометрических выражений",
                difficulty,
                answer);

            if (templateId == "trig-formula-double-angle-eval")
            {
                int k = GetStructuredInt(p, "k");
                string cosValue = GetStructuredParam(p, "cosValue");
                string sinValue = GetStructuredParam(p, "sinValue");

                sol.AddStep(
                    "Находим синус угла",
                    null,
                    $"\\sin\\alpha={sinValue}",
                    "Поскольку угол α находится в первой четверти, синус положителен. Его находим из основного тригонометрического тождества.");

                sol.AddStep(
                    "Используем формулу двойного угла",
                    null,
                    "\\sin 2\\alpha=2\\sin\\alpha\\cos\\alpha",
                    "Синус двойного угла равен удвоенному произведению синуса и косинуса исходного угла.");

                sol.AddStep(
                    "Подставляем данные",
                    null,
                    $"{k}\\sin 2\\alpha={k}\\cdot 2\\cdot {sinValue}\\cdot {cosValue}={answer}",
                    "Подставляем значения синуса и косинуса и выполняем умножение.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем точное значение выражения.");

                return sol;
            }

            if (templateId == "trig-formula-simplify-square")
            {
                string expression = GetStructuredParam(p, "expression");
                string identity = GetStructuredParam(p, "identity");
                string simplified = GetStructuredParam(p, "simplified");

                sol.AddStep(
                    "Раскрываем квадрат суммы или разности",
                    null,
                    expression,
                    "Используем формулы квадрата суммы или квадрата разности и основное тригонометрическое тождество.");

                sol.AddStep(
                    "Применяем формулу двойного угла",
                    null,
                    identity,
                    "Заменяем произведение 2 sin α cos α выражением sin 2α.");

                sol.AddStep(
                    "Сокращаем противоположные слагаемые",
                    null,
                    simplified,
                    "После подстановки тождества слагаемые с sin 2α сокращаются.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем результат упрощения.");

                return sol;
            }

            if (templateId == "trig-formula-main-identity")
            {
                int kBase = GetStructuredInt(p, "k");
                string expression = GetStructuredParam(p, "expression");

                sol.AddStep(
                    "Основное тригонометрическое тождество",
                    null,
                    "\\sin^2\\alpha+\\cos^2\\alpha=1",
                    "Выражаем 1 − cos² α через sin² α.");

                sol.AddStep(
                    "Преобразование выражения",
                    null,
                    expression,
                    "Выносим общий коэффициент k за скобки.");

                sol.AddStep(
                    "Подстановка тождества",
                    null,
                    $"{kBase}(1-\\cos^2\\alpha)={answer}",
                    "По основному тождеству выражение 1 − cos² α равно sin² α.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем упрощённое тригонометрическое выражение.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 102. ОБРАТНЫЕ ТРИГОНОМЕТРИЧЕСКИЕ ФУНКЦИИ
        // ============================================================

        private static StructuredSolution BuildInverseTrigSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Вычисление выражений с обратными тригонометрическими функциями",
                difficulty,
                answer);

            if (templateId == "inverse-trig-composition-cos-arcsin")
            {
                int numerator = GetStructuredInt(p, "numerator");
                int denominator = GetStructuredInt(p, "denominator");
                int adjacent = GetStructuredInt(p, "adjacent");

                sol.AddStep(
                    "Вводим вспомогательный угол",
                    null,
                    $"\\alpha=\\arcsin\\frac{{{numerator}}}{{{denominator}}}",
                    $"По определению arcsin получаем sin α = {numerator}/{denominator}.");

                sol.AddStep(
                    "Определяем знак косинуса",
                    null,
                    "-\\frac{\\pi}{2}\\le\\alpha\\le\\frac{\\pi}{2}",
                    "Значения arcsin лежат в указанном промежутке, где косинус неотрицателен.");

                sol.AddStep(
                    "Применяем основное тождество",
                    null,
                    $"\\cos\\alpha=\\sqrt{{1-\\sin^2\\alpha}}" +
                    $"=\\sqrt{{1-\\left(\\frac{{{numerator}}}{{{denominator}}}\\right)^2}}",
                    "Выражаем косинус через синус. Выбираем неотрицательный корень.");

                sol.AddStep(
                    "Вычисляем корень",
                    null,
                    $"\\cos\\alpha=\\frac{{{adjacent}}}{{{denominator}}}",
                    $"Так как {denominator}² − {numerator}² = {adjacent}², извлекаем квадратный корень.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Возвращаемся к исходному выражению cos(arcsin(...)).");

                return sol;
            }

            if (templateId == "inverse-trig-negative-args" ||
                templateId == "inverse-trig-tabular-sum")
            {
                string expression = GetStructuredParam(p, "expression");
                string firstAngle = GetStructuredParam(p, "firstAngle");
                string secondAngle = GetStructuredParam(p, "secondAngle");

                sol.AddStep(
                    "Находим первое табличное значение",
                    null,
                    firstAngle,
                    "Используем главные значения обратной тригонометрической функции с учётом её области значений.");

                sol.AddStep(
                    "Находим второе табличное значение",
                    null,
                    secondAngle,
                    "Для arcsin выбираем значение из диапазона [−90°, 90°], а для arccos — из диапазона [0°, 180°].");

                sol.AddStep(
                    "Складываем углы",
                    null,
                    $"{firstAngle}+{secondAngle}={answer}^\\circ",
                    $"Складываем найденные углы в выражении {expression}.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем числовое значение суммы в градусах.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 103. ТРИГОНОМЕТРИЧЕСКИЕ УРАВНЕНИЯ
        // ============================================================

        private static StructuredSolution BuildTrigonometricEquationSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение тригонометрического уравнения",
                difficulty,
                answer);

            if (templateId == "trig-eq-quadratic-substitution")
            {
                string polynomial = GetStructuredParam(p, "polynomialT");
                string root1 = GetStructuredParam(p, "root1");
                string root2 = GetStructuredParam(p, "root2");
                string solution1 = GetStructuredParam(p, "solution1");
                string solution2 = GetStructuredParam(p, "solution2");

                sol.AddStep(
                    "Вводим замену",
                    null,
                    "t=\\cos x",
                    "Поскольку cos x принимает значения от −1 до 1, получаем квадратное уравнение относительно t.");

                sol.AddStep(
                    "Решаем квадратное уравнение",
                    null,
                    polynomial,
                    "Раскладываем квадратный трёхчлен на множители и находим допустимые значения t.");

                sol.AddStep(
                    "Возвращаемся к переменной x",
                    null,
                    $"\\cos x={root1}\\quad\\text{{или}}\\quad\\cos x={root2}",
                    "Каждому допустимому значению косинуса соответствует семейство решений тригонометрического уравнения.");

                sol.AddStep(
                    "Решаем простые тригонометрические уравнения",
                    null,
                    $"{solution1};\\qquad {solution2}",
                    "Записываем общие решения для обоих значений косинуса с целым параметром k.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Объединяем все семейства решений в одну запись.");

                return sol;
            }

            if (templateId == "trig-eq-simple-cos")
            {
                string equation = GetStructuredParam(p, "equation");
                string cosValue = GetStructuredParam(p, "cosValue");
                string angle = GetStructuredParam(p, "angle");

                sol.AddStep(
                    "Изолируем косинус",
                    null,
                    equation,
                    "Переносим свободное слагаемое и делим обе части уравнения на коэффициент перед cos x.");

                sol.AddStep(
                    "Получаем табличное значение",
                    null,
                    $"\\cos x={cosValue}",
                    "Сопоставляем значение косинуса с соответствующим табличным углом.");

                sol.AddStep(
                    "Записываем общее решение",
                    null,
                    $"x=\\pm {angle}+2\\pi k,\\qquad k\\in\\mathbb Z",
                    "Косинус принимает одно и то же значение при симметричных углах, а период функции равен 2π.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем все решения уравнения.");

                return sol;
            }

            if (templateId == "trig-eq-simple-sin")
            {
                string equation = GetStructuredParam(p, "equation");
                string sinValue = GetStructuredParam(p, "sinValue");
                string angle = GetStructuredParam(p, "angle");

                sol.AddStep(
                    "Изолируем синус",
                    null,
                    equation,
                    "Переносим свободное слагаемое и делим обе части на коэффициент перед sin x.");

                sol.AddStep(
                    "Определяем табличный угол",
                    null,
                    $"\\sin x={sinValue}",
                    "Находим угол, синус которого равен полученному числу.");

                sol.AddStep(
                    "Записываем общее решение",
                    null,
                    $"x=(-1)^k {angle}+\\pi k,\\qquad k\\in\\mathbb Z",
                    "Общее решение уравнения sin x = sin α записывается через целый параметр k.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем семейство всех решений.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 104. ГЕОМЕТРИЧЕСКИЙ И ФИЗИЧЕСКИЙ СМЫСЛ ПРОИЗВОДНОЙ
        // ============================================================

        private static StructuredSolution BuildDerivativeMeaningSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Применение производной",
                difficulty,
                answer);

            if (templateId == "derivative-meaning-tangent-angle")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int x0 = GetStructuredInt(p, "x0");
                int slope = GetStructuredInt(p, "slope");
                int angle = GetStructuredInt(p, "angle");
                string function = GetStructuredParam(p, "function");
                string derivative = GetStructuredParam(p, "derivative");

                sol.AddStep(
                    "Находим производную функции",
                    null,
                    $"f'(x)={derivative}",
                    "Производная квадратичной функции ax² + bx равна 2ax + b.");

                sol.AddStep(
                    "Вычисляем угловой коэффициент касательной",
                    null,
                    $"k=f'({x0})={2 * a}\\cdot {x0}+({b})={slope}",
                    "Угловой коэффициент касательной равен значению производной в точке касания.");

                sol.AddStep(
                    "Связываем коэффициент с углом",
                    null,
                    $"\\tan\\alpha=k={slope}",
                    "Угол наклона касательной определяется условием tan α = k.");

                sol.AddStep(
                    "Находим угол",
                    null,
                    $"\\alpha=\\arctan({slope})\\approx {angle}^\\circ",
                    $"Для функции {function} берём угол наклона в диапазоне от 0° до 180°.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем приближённое значение угла в градусах.");

                return sol;
            }

            if (templateId == "derivative-meaning-slope")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int x0 = GetStructuredInt(p, "x0");
                int slope = GetStructuredInt(p, "slope");
                string derivative = GetStructuredParam(p, "derivative");

                sol.AddStep(
                    "Находим производную",
                    null,
                    $"f'(x)={derivative}",
                    "Используем правило: производная ax² равна 2ax, производная bx равна b, производная константы равна нулю.");

                sol.AddStep(
                    "Подставляем абсциссу точки",
                    null,
                    $"f'({x0})=2\\cdot {a}\\cdot {x0}+({b})",
                    "Для нахождения углового коэффициента касательной вычисляем производную в заданной точке.");

                sol.AddStep(
                    "Вычисляем угловой коэффициент",
                    null,
                    $"k=f'({x0})={slope}",
                    "Выполняем арифметические действия.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем угловой коэффициент касательной.");

                return sol;
            }

            if (templateId == "derivative-meaning-physics-velocity")
            {
                int t0 = GetStructuredInt(p, "t0");
                int velocity = GetStructuredInt(p, "velocity");

                sol.AddStep(
                    "Связь скорости и производной пути",
                    null,
                    "v(t)=s'(t)",
                    "Мгновенная скорость равна производной функции пути по времени.");

                sol.AddStep(
                    "Находим производную закона движения",
                    null,
                    "\\frac{d}{dt}(3t^2)=6t",
                    "Применяем правило дифференцирования степенной функции.");

                sol.AddStep(
                    "Подставляем момент времени",
                    null,
                    $"v({t0})=6\\cdot {t0}={velocity}",
                    "Вычисляем значение скорости в заданный момент времени.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем скорость в метрах в секунду.");

                return sol;
            }

            return sol;
        }

        // ============================================================
        // 105. ПРАВИЛА ДИФФЕРЕНЦИРОВАНИЯ
        // ============================================================

        private static StructuredSolution BuildDerivativeRulesSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Применение правил дифференцирования",
                difficulty,
                answer);

            if (templateId == "derivative-power-rule")
            {
                int aCoeff = GetStructuredInt(p, "aCoeff");
                int pwr = GetStructuredInt(p, "pwr");
                int newCoeff = GetStructuredInt(p, "newCoeff");
                int newPwr = GetStructuredInt(p, "newPwr");

                sol.AddStep(
                    "Применяем правило дифференцирования степени",
                    null,
                    "\\frac{d}{dx}(ax^n)=anx^{n-1}",
                    "При дифференцировании степенной функции показатель степени становится коэффициентом, а сам показатель уменьшается на единицу.");

                sol.AddStep(
                    "Подставляем коэффициент и показатель",
                    null,
                    $"y'={aCoeff}\\cdot {pwr}x^{{{pwr}-1}}",
                    "Умножаем исходный коэффициент на показатель степени.");

                sol.AddStep(
                    "Вычисляем коэффициент и показатель",
                    null,
                    $"y'={newCoeff}x^{{{newPwr}}}",
                    "Выполняем умножение коэффициентов и упрощаем показатель степени.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем производную исходной функции.");

                return sol;
            }

            if (templateId == "derivative-value-at-point")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int c = GetStructuredInt(p, "c");
                int x0 = GetStructuredInt(p, "x0");
                int derivativeValue = GetStructuredInt(p, "derivativeValue");

                sol.AddStep(
                    "Находим производную каждого слагаемого",
                    null,
                    $"f'(x)={3 * a}x^2-{2 * b}x+{c}",
                    "Используем правило производной степенной функции для кубического, квадратного и линейного слагаемых.");

                sol.AddStep(
                    "Подставляем заданную точку",
                    null,
                    $"f'({x0})={3 * a}\\cdot {x0}^2-{2 * b}\\cdot {x0}+{c}",
                    "Вместо x подставляем x₀ в выражение производной.");

                sol.AddStep(
                    "Выполняем арифметические действия",
                    null,
                    $"f'({x0})={derivativeValue}",
                    "Сначала возводим x₀ в квадрат, затем выполняем умножение и сложение с учётом знаков.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение производной в заданной точке.");

                return sol;
            }

            if (templateId == "derivative-product-rule")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int x0 = GetStructuredInt(p, "x0");
                int derivativeValue = GetStructuredInt(p, "derivativeValue");

                sol.AddStep(
                    "Раскрываем скобки",
                    null,
                    $"f(x)=(x-{a})(x^2+{b})" +
                    $"=x^3-{a}x^2+{b}x-{a * b}",
                    "Умножаем каждый член первой скобки на каждый член второй.");

                sol.AddStep(
                    "Дифференцируем многочлен",
                    null,
                    $"f'(x)=3x^2-{2 * a}x+{b}",
                    "Применяем правило степени к каждому слагаемому; производная постоянного слагаемого равна нулю.");

                sol.AddStep(
                    "Подставляем заданное значение x",
                    null,
                    $"f'({x0})=3\\cdot {x0}^2-{2 * a}\\cdot {x0}+{b}={derivativeValue}",
                    "Подставляем x₀ и выполняем вычисления.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение производной в заданной точке.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 106. АКСИОМЫ СТЕРЕОМЕТРИИ
        // ============================================================

        private static StructuredSolution BuildStereometryAxiomsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Применение аксиом стереометрии",
                difficulty,
                answer);

            if (templateId == "stereometry-three-points-axiom")
            {
                sol.AddStep(
                    "Вспоминаем аксиому",
                    null,
                    "Через любые три точки, не лежащие на одной прямой, проходит единственная плоскость.",
                    "Условие задачи гарантирует, что три точки неколлинеарны.");

                sol.AddStep(
                    "Определяем минимальное количество точек",
                    null,
                    "3",
                    "Две точки определяют прямую, а для однозначного задания плоскости требуются три неколлинеарные точки.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем минимальное количество точек.");

                return sol;
            }

            int n = GetStructuredInt(p, "n");
            int combinations;

            if (templateId == "stereometry-axioms-planes-count")
            {
                combinations = n * (n - 1) * (n - 2) / 6;

                sol.AddStep(
                    "Определяем условие задания плоскости",
                    null,
                    "Плоскость однозначно задаётся тремя неколлинеарными точками.",
                    "По условию никакие три точки не лежат на одной прямой.");

                sol.AddStep(
                    "Подсчитываем количество троек",
                    null,
                    $"C_n^3=\\frac{{n(n-1)(n-2)}}{{6}}" +
                    $"=\\frac{{{n}({n}-1)({n}-2)}}{{6}}",
                    "Каждая комбинация из трёх точек задаёт одну плоскость, а порядок выбора точек не имеет значения.");

                sol.AddStep(
                    "Вычисляем число плоскостей",
                    null,
                    $"C_{n}^3={combinations}",
                    "Подставляем число точек и вычисляем биномиальный коэффициент.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем количество различных плоскостей.");

                return sol;
            }

            if (templateId == "stereometry-lines-count")
            {
                combinations = n * (n - 1) / 2;

                sol.AddStep(
                    "Вспоминаем свойство прямой",
                    null,
                    "Через любые две различные точки проходит единственная прямая.",
                    "По условию никакие три точки не лежат на одной прямой, поэтому каждая пара задаёт отдельную прямую.");

                sol.AddStep(
                    "Подсчитываем количество пар точек",
                    null,
                    $"C_n^2=\\frac{{n(n-1)}}{{2}}" +
                    $"=\\frac{{{n}({n}-1)}}{{2}}",
                    "Порядок выбора двух точек не имеет значения, поэтому общее количество пар равно C(n, 2).");

                sol.AddStep(
                    "Вычисляем число прямых",
                    null,
                    $"C_{n}^2={combinations}",
                    "Подставляем число точек и вычисляем биномиальный коэффициент.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем количество различных прямых.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 107. СКРЕЩИВАЮЩИЕСЯ ПРЯМЫЕ
        // ============================================================

        private static StructuredSolution BuildSkewLinesSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Нахождение угла между скрещивающимися прямыми",
                difficulty,
                answer);

            string l1 = GetStructuredParam(p, "L1");
            string l2 = GetStructuredParam(p, "L2");
            string explanation = GetStructuredParam(p, "explanation");
            int angle = GetStructuredInt(p, "angle");

            sol.AddStep(
                "Устанавливаем взаимное расположение прямых",
                null,
                $"a={l1},\\qquad b={l2}",
                "Скрещивающиеся прямые не пересекаются и не являются параллельными; они лежат в разных плоскостях.");

            sol.AddStep(
                "Заменяем одну из прямых параллельной",
                null,
                $"\\angle(a,b)=\\angle(a,b')",
                "Угол между скрещивающимися прямыми определяется как угол между пересекающимися прямыми, соответственно параллельными исходным.");

            sol.AddStep(
                "Используем геометрию куба",
                null,
                $"{explanation}",
                "По свойствам рёбер, диагоналей граней и симметрии куба определяем угол между соответствующими направлениями.");

            sol.AddStep(
                "Записываем угол",
                null,
                $"\\alpha={angle}^{{\\circ}}",
                "Берём меньший угол между направлениями прямых.");

            sol.AddStep(
                "Ответ",
                null,
                answer,
                "Записываем градусную меру искомого угла.");

            return sol;
        }


        // ============================================================
        // 108. ПАРАЛЛЕЛЬНОСТЬ ПРЯМОЙ И ПЛОСКОСТИ
        // ============================================================

        private static StructuredSolution BuildParallelLinePlaneSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Признаки и свойства параллельности прямой и плоскости",
                difficulty,
                answer);

            if (templateId == "parallel-line-plane-equidistant-property")
            {
                int distH = GetStructuredInt(p, "distH");

                sol.AddStep(
                    "Используем свойство параллельной прямой",
                    null,
                    "a\\parallel\\alpha",
                    "Если прямая параллельна плоскости, то все точки этой прямой имеют одинаковое расстояние до плоскости.");

                sol.AddStep(
                    "Переносим расстояние на точку B",
                    null,
                    $"d(A,\\alpha)={distH}\\text{{ см}}",
                    "Точки A и B лежат на одной прямой, параллельной плоскости, поэтому их расстояния до плоскости равны.");

                sol.AddStep(
                    "Получаем искомое расстояние",
                    null,
                    $"d(B,\\alpha)=d(A,\\alpha)={distH}\\text{{ см}}",
                    "Используем равенство расстояний всех точек прямой, параллельной плоскости.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние от точки B до плоскости.");

                return sol;
            }

            if (templateId == "parallel-line-plane-parallelogram-edge")
            {
                int aSide = GetStructuredInt(p, "aSide");

                sol.AddStep(
                    "Используем свойства параллелограмма",
                    null,
                    "AB\\parallel CD,\\qquad AB=CD",
                    "Противоположные стороны параллелограмма параллельны и равны.");

                sol.AddStep(
                    "Учитываем принадлежность стороне плоскости",
                    null,
                    "AB\\subset\\alpha",
                    "Прямая AB лежит в плоскости α, а CD параллельна AB и не пересекает плоскость α.");

                sol.AddStep(
                    "Находим длину противоположной стороны",
                    null,
                    $"CD=AB={aSide}\\text{{ см}}",
                    "Так как противоположные стороны равны, длина CD равна длине AB.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем длину отрезка CD.");

                return sol;
            }

            if (templateId == "parallel-line-plane-similarity")
            {
                int m = GetStructuredInt(p, "m");
                int n = GetStructuredInt(p, "n");
                int baseSide = GetStructuredInt(p, "baseSide");
                int segment = GetStructuredInt(p, "segment");

                sol.AddStep(
                    "Устанавливаем подобие треугольников",
                    null,
                    "MN\\parallel AC\\quad\\Longrightarrow\\quad\\triangle BMN\\sim\\triangle BAC",
                    "По параллельности MN и AC соответствующие углы равны, поэтому треугольники BMN и BAC подобны.");

                sol.AddStep(
                    "Находим коэффициент подобия",
                    null,
                    $"k=\\frac{{BM}}{{BA}}=\\frac{{{m}}}{{{m}+{n}}}",
                    "Из отношения BM:MA = m:n следует BA = BM + MA, то есть BM/BA = m/(m+n).");

                sol.AddStep(
                    "Составляем пропорцию для стороны MN",
                    null,
                    $"\\frac{{MN}}{{{baseSide}}}=\\frac{{{m}}}{{{m + n}}}",
                    "Соответствующие стороны подобных треугольников пропорциональны.");

                sol.AddStep(
                    "Вычисляем длину MN",
                    null,
                    $"MN=\\frac{{{m}\\cdot {baseSide}}}{{{m + n}}}={segment}\\text{{ см}}",
                    "Умножаем AC на коэффициент подобия.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем длину отрезка MN.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 109. ПАРАЛЛЕЛЬНОСТЬ ПЛОСКОСТЕЙ
        // ============================================================

        private static StructuredSolution BuildParallelPlanesSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Применение свойства параллельных плоскостей",
                difficulty,
                answer);

            if (templateId == "parallel-planes-equal-segments")
            {
                int segVal = GetStructuredInt(p, "segVal");

                sol.AddStep(
                    "Используем свойство параллельных плоскостей",
                    null,
                    "\\alpha\\parallel\\beta",
                    "Отрезки параллельных прямых, заключённые между двумя параллельными плоскостями, равны.");

                sol.AddStep(
                    "Применяем свойство к отрезкам",
                    null,
                    "AB=CD",
                    "По условию отрезки AB и CD заключены между одними и теми же параллельными плоскостями и лежат на параллельных прямых.");

                sol.AddStep(
                    "Подставляем известную длину",
                    null,
                    $"CD=AB={segVal}\\text{{ см}}",
                    "Длина CD равна известной длине AB.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем длину отрезка CD.");

                return sol;
            }

            int sa1 = GetStructuredInt(p, "SA1");
            int a1a2 = GetStructuredInt(p, "A1A2");
            int bGap = GetStructuredInt(p, "BGap");
            int sb1 = GetStructuredInt(p, "SB1");
            int sa2 = sa1 + a1a2;
            int sb2 = sb1 + bGap;

            sol.AddStep(
                "Находим полную длину первого отрезка",
                null,
                $"SA_2=SA_1+A_1A_2={sa1}+{a1a2}={sa2}",
                "Складываем известные части отрезка SA₂.");

            sol.AddStep(
                "Выражаем полную длину второго отрезка",
                null,
                $"SB_2=SB_1+B_1B_2=x+{bGap}",
                "Обозначаем искомую длину SB₁ через x и прибавляем известную длину B₁B₂.");

            sol.AddStep(
                "Используем подобие треугольников",
                null,
                $"\\frac{{{sa1}}}{{{sa2}}}=\\frac{{x}}{{x+{bGap}}}",
                "По теореме о пропорциональных отрезках, образованных параллельными плоскостями, соответствующие отрезки на сторонах угла пропорциональны.");

            sol.AddStep(
                "Решаем пропорцию",
                null,
                $"{sa1}(x+{bGap})={sa2}x",
                $"После раскрытия скобок и переноса слагаемых получаем {sa1 * bGap} = {a1a2}x.");

            sol.AddStep(
                "Вычисляем x",
                null,
                $"x=\\frac{{{sa1 * bGap}}}{{{a1a2}}}={sb1}",
                "Делим произведение SA₁ и B₁B₂ на A₁A₂.");

            sol.AddStep(
                "Ответ",
                null,
                answer,
                "Записываем длину отрезка SB₁.");

            return sol;
        }


        // ============================================================
        // 110. ПЕРПЕНДИКУЛЯРНОСТЬ ПРЯМОЙ И ПЛОСКОСТИ
        // ============================================================

        private static StructuredSolution BuildPerpLinePlaneSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Перпендикулярность прямой и плоскости",
                difficulty,
                answer);

            if (templateId == "perp-line-plane-three-perpendiculars")
            {
                int SA = GetStructuredInt(p, "SA");
                int AB = GetStructuredInt(p, "AB");
                int SB = GetStructuredInt(p, "SB");

                sol.AddStep(
                    "Определяем проекцию наклонной",
                    null,
                    "SA\\perp\\alpha,\\qquad AB\\subset\\alpha",
                    "Точка A является основанием перпендикуляра из S к плоскости α, поэтому AB — проекция наклонной SB на эту плоскость.");

                sol.AddStep(
                    "Применяем теорему о трёх перпендикулярах",
                    null,
                    "AB\\perp BC\\quad\\Longrightarrow\\quad SB\\perp BC",
                    "Если прямая в плоскости перпендикулярна проекции наклонной на эту плоскость, то она перпендикулярна и самой наклонной.");

                sol.AddStep(
                    "Определяем искомое расстояние",
                    null,
                    $"d(S,BC)=SB",
                    "Отрезок SB соединяет точку S с точкой B на BC и перпендикулярен BC, следовательно, его длина является искомым расстоянием.");

                sol.AddStep(
                    "Вычисляем длину SB",
                    null,
                    $"SB=\\sqrt{{{SA}^2+{AB}^2}}" +
                    $"=\\sqrt{{{SA * SA}+{AB * AB}}}={SB}",
                    "Треугольник SAB прямоугольный при A, поэтому применяем теорему Пифагора.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние от точки S до прямой BC.");

                return sol;
            }

            if (templateId == "perp-line-plane-distance-medium")
            {
                int AB = GetStructuredInt(p, "AB");
                int BC = GetStructuredInt(p, "BC");
                int SA = GetStructuredInt(p, "SA");
                int AH = GetStructuredInt(p, "AH");
                int SH = GetStructuredInt(p, "SH");

                sol.AddStep(
                    "Находим половину основания",
                    null,
                    $"BH=\\frac{{BC}}{{2}}=\\frac{{{BC}}}{{2}}={BC / 2}",
                    "В равнобедренном треугольнике медиана к основанию является высотой и делит основание пополам.");

                sol.AddStep(
                    "Находим высоту треугольника",
                    null,
                    $"AH=\\sqrt{{AB^2-BH^2}}" +
                    $"=\\sqrt{{{AB}^2-({BC / 2})^2}}={AH}",
                    "В прямоугольном треугольнике ABH применяем теорему Пифагора.");

                sol.AddStep(
                    "Используем перпендикулярность SA плоскости",
                    null,
                    "SA\\perp\\alpha\\quad\\Longrightarrow\\quad SA\\perp AH",
                    "Прямая, перпендикулярная плоскости, перпендикулярна любой прямой этой плоскости, проходящей через основание перпендикуляра.");

                sol.AddStep(
                    "Находим SH",
                    null,
                    $"SH=\\sqrt{{SA^2+AH^2}}" +
                    $"=\\sqrt{{{SA}^2+{AH}^2}}={SH}",
                    "Треугольник SAH прямоугольный при A. Отрезок SH перпендикулярен BC, поэтому его длина равна расстоянию от S до BC.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем искомое расстояние.");

                return sol;
            }

            if (templateId == "perp-line-plane-definition")
            {
                string line = GetStructuredParam(p, "line", "l");
                string first = GetStructuredParam(p, "first", "a");
                string second = GetStructuredParam(p, "second", "b");
                string plane = GetStructuredParam(p, "plane", "\\alpha");

                sol.AddStep(
                    "Проверяем условие признака",
                    null,
                    $"{first}\\subset{plane},\\quad {second}\\subset{plane}",
                    "Обе прямые лежат в одной плоскости и пересекаются.");

                sol.AddStep(
                    "Применяем признак перпендикулярности",
                    null,
                    $"{line}\\perp{first},\\qquad {line}\\perp{second}",
                    "По условию прямая перпендикулярна двум пересекающимся прямым данной плоскости.");

                sol.AddStep(
                    "Делаем вывод",
                    null,
                    $"{line}\\perp{plane}",
                    "Если прямая перпендикулярна двум пересекающимся прямым плоскости, то она перпендикулярна этой плоскости.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем положение прямой относительно плоскости.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 111. УГЛЫ В ПРОСТРАНСТВЕ
        // ============================================================

        private static StructuredSolution BuildSpaceAnglesSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Нахождение углов в пространстве",
                difficulty,
                answer);

            if (templateId == "space-angles-three-cosines")
            {
                int alpha = GetStructuredInt(p, "Alpha");
                int beta = GetStructuredInt(p, "Beta");
                string alphaCos = GetStructuredParam(p, "AlphaCos");
                string betaCos = GetStructuredParam(p, "BetaCos");

                sol.AddStep(
                    "Определяем угол с плоскостью",
                    null,
                    $"\\alpha={alpha}^{{\\circ}}",
                    "Угол между прямой и плоскостью равен углу между прямой и её ортогональной проекцией на плоскость.");

                sol.AddStep(
                    "Применяем теорему о трёх косинусах",
                    null,
                    "\\cos\\varphi=\\cos\\alpha\\cdot\\cos\\beta",
                    "Если одна прямая образует с плоскостью угол α, а вторая лежит в этой плоскости и образует с проекцией первой угол β, то косинус угла между прямыми равен произведению cos α и cos β.");

                sol.AddStep(
                    "Подставляем табличные значения",
                    null,
                    $"\\cos\\varphi={alphaCos}\\cdot {betaCos}",
                    "Подставляем косинусы заданных стандартных углов.");

                sol.AddStep(
                    "Вычисляем произведение",
                    null,
                    $"\\cos\\varphi={answer}",
                    "Перемножаем числовые коэффициенты и упрощаем радикалы.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем точное значение косинуса угла между прямыми.");

                return sol;
            }

            if (templateId == "space-angles-inclined-line")
            {
                string length = GetStructuredParam(p, "L");
                string angle = GetStructuredParam(p, "Angle");
                string height = GetStructuredParam(p, "H");
                string formula = GetStructuredParam(p, "Formula");

                sol.AddStep(
                    "Связываем наклонную и её проекцию",
                    null,
                    $"l={length}\\text{{ см}},\\quad \\alpha={angle}^{{\\circ}}",
                    "Длина перпендикуляра, опущенного из точки к плоскости, является противолежащим катетом в прямоугольном треугольнике с гипотенузой-наклонной.");

                sol.AddStep(
                    "Используем синус угла между прямой и плоскостью",
                    null,
                    "h=l\\sin\\alpha",
                    "Высота равна длине наклонной, умноженной на синус угла между наклонной и плоскостью.");

                sol.AddStep(
                    "Подставляем значения",
                    null,
                    $"h={length}\\sin {angle}^{{\\circ}}={formula}",
                    "Подставляем длину наклонной и табличное значение синуса.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    $"Записываем длину перпендикуляра: {height} см.");

                return sol;
            }

            if (templateId == "space-angles-cube-face-diagonal")
            {
                string diagonal = GetStructuredParam(p, "Diagonal");
                string plane = GetStructuredParam(p, "Plane");

                sol.AddStep(
                    "Находим проекцию диагонали",
                    null,
                    $"\\operatorname{{proj}}_{{{plane}}}({diagonal})",
                    "Ортогональная проекция диагонали боковой грани куба на параллельную ей плоскость совпадает со стороной квадратной грани.");

                sol.AddStep(
                    "Используем свойства квадрата",
                    null,
                    "\\tan\\alpha=\\frac{a}{a}=1",
                    "Диагональ квадрата равна a√2, а её проекция на сторону — a. Поэтому тангенс угла диагонали с плоскостью равен a/(a√2) = 1/√2; эквивалентно угол между диагональю и стороной квадрата равен 45°.");

                sol.AddStep(
                    "Записываем искомый угол",
                    null,
                    "\\alpha=45^{\\circ}",
                    "Диагональ квадрата образует с его стороной угол 45°.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем градусную меру угла между прямой и плоскостью.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 112. РАССТОЯНИЯ В ПРОСТРАНСТВЕ
        // ============================================================

        private static StructuredSolution BuildSpaceDistancesSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Нахождение расстояний в пространстве",
                difficulty,
                answer);

            if (templateId == "space-distances-point-to-triangle")
            {
                int L = GetStructuredInt(p, "L");
                int R = GetStructuredInt(p, "R");
                int H = GetStructuredInt(p, "H");
                int radicand = L * L - R * R;

                sol.AddStep(
                    "Определяем проекцию точки",
                    null,
                    $"MA=MB=MC={L}\\text{{ см}}",
                    "Точка, равноудалённая от всех вершин правильного треугольника, проектируется в центр его описанной окружности.");

                sol.AddStep(
                    "Получаем прямоугольный треугольник",
                    null,
                    $"h^2+R^2=L^2",
                    "Высота h, радиус описанной окружности R и расстояние от M до вершины образуют прямоугольный треугольник.");

                sol.AddStep(
                    "Выражаем искомую высоту",
                    null,
                    $"h=\\sqrt{{L^2-R^2}}" +
                    $"=\\sqrt{{{L}^2-{R}^2}}=\\sqrt{{{radicand}}}={H}",
                    "Подставляем данные и извлекаем квадратный корень.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние от точки M до плоскости треугольника.");

                return sol;
            }

            if (templateId == "space-distances-line-to-plane")
            {
                int cEdge = GetStructuredInt(p, "cEdge");

                sol.AddStep(
                    "Определяем взаимное расположение",
                    null,
                    "A_1B_1\\parallel ABCD",
                    "Верхнее ребро A₁B₁ лежит в плоскости верхнего основания параллелепипеда, которая параллельна плоскости нижнего основания ABCD.");

                sol.AddStep(
                    "Выбираем перпендикуляр",
                    null,
                    "AA_1\\perp ABCD",
                    "Боковое ребро прямоугольного параллелепипеда перпендикулярно основанию.");

                sol.AddStep(
                    "Находим расстояние",
                    null,
                    $"d(A_1B_1,ABCD)=AA_1={cEdge}\\text{{ см}}",
                    "Расстояние между параллельной прямой и плоскостью равно длине перпендикуляра между ними.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние от прямой до плоскости.");

                return sol;
            }

            if (templateId == "space-distances-cube-planes")
            {
                int a = GetStructuredInt(p, "a");

                sol.AddStep(
                    "Определяем расстояние между гранями",
                    null,
                    "\\alpha\\parallel\\beta",
                    "Противоположные грани куба лежат в параллельных плоскостях.");

                sol.AddStep(
                    "Выбираем общий перпендикуляр",
                    null,
                    "AA_1\\perp ABCD",
                    "Ребро куба перпендикулярно обеим противоположным граням и является перпендикуляром между их плоскостями.");

                sol.AddStep(
                    "Записываем расстояние",
                    null,
                    $"d(ABCD,A_1B_1C_1D_1)=AA_1={a}\\text{{ см}}",
                    "Расстояние между противоположными гранями равно длине ребра куба.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем расстояние между плоскостями граней.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 113. СЕЧЕНИЯ МНОГОГРАННИКОВ
        // ============================================================

        private static StructuredSolution BuildCrossSectionsSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Нахождение площадей сечений многогранников",
                difficulty,
                answer);

            if (templateId == "cross-sections-cube-diagonal")
            {
                int a = GetStructuredInt(p, "a");
                int aSq = GetStructuredInt(p, "aSq");

                sol.AddStep(
                    "Определяем форму сечения",
                    null,
                    "S=a\\cdot a\\sqrt{2}",
                    "Диагональное сечение куба является прямоугольником со сторонами a и диагональю квадратной грани a√2.");

                sol.AddStep(
                    "Вычисляем площадь",
                    null,
                    $"S={a}\\cdot {a}\\sqrt{{2}}={aSq}\\sqrt{{2}}",
                    "Умножаем длины сторон диагонального сечения.");

                sol.AddStep(
                    "Выполняем требуемое деление",
                    null,
                    $"\\frac{{S}}{{\\sqrt{{2}}}}=\\frac{{{aSq}\\sqrt{{2}}}}{{\\sqrt{{2}}}}={aSq}",
                    "Сокращаем √2, поскольку в ответе требуется записать S/√2.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение отношения S/√2.");

                return sol;
            }

            if (templateId == "cross-sections-cube-diagonal-medium")
            {
                int a = GetStructuredInt(p, "a");
                int aSq = GetStructuredInt(p, "aSq");

                sol.AddStep(
                    "Находим диагональ квадратной грани",
                    null,
                    $"d=a\\sqrt{{2}}={a}\\sqrt{{2}}",
                    "Диагональ квадрата со стороной a равна a√2.");

                sol.AddStep(
                    "Определяем стороны сечения",
                    null,
                    $"a={a},\\qquad d={a}\\sqrt{{2}}",
                    "Диагональное сечение куба — прямоугольник, стороны которого равны ребру куба и диагонали его грани.");

                sol.AddStep(
                    "Вычисляем площадь сечения",
                    null,
                    $"S=a\\cdot d={a}\\cdot {a}\\sqrt{{2}}={aSq}\\sqrt{{2}}",
                    "Умножаем длины сторон прямоугольника.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем площадь диагонального сечения.");

                return sol;
            }

            if (templateId == "cross-sections-pyramid-half")
            {
                int sBase = GetStructuredInt(p, "sBase");
                int sSec = GetStructuredInt(p, "sSec");

                sol.AddStep(
                    "Находим коэффициент подобия",
                    null,
                    "k=\\frac{1}{2}",
                    "Сечение параллельно основанию, а расстояние от вершины пирамиды до плоскости сечения равно половине высоты пирамиды.");

                sol.AddStep(
                    "Используем отношение площадей",
                    null,
                    "\\frac{S_{\\text{сеч}}}{S_{\\text{осн}}}=k^2",
                    "Площади подобных фигур относятся как квадраты коэффициента подобия.");

                sol.AddStep(
                    "Находим площадь сечения",
                    null,
                    $"S_{{\\text{{сеч}}}}=\\frac{{1}}{{4}}\\cdot {sBase}={sSec}",
                    "Подставляем площадь основания и коэффициент подобия 1/2.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем площадь сечения пирамиды.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 114. ПОКАЗАТЕЛЬНАЯ ФУНКЦИЯ
        // ============================================================

        private static StructuredSolution BuildExponentialFunctionSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Исследование показательной функции",
                difficulty,
                answer);

            if (templateId == "exp-func-max-value-quadratic")
            {
                int aBase = GetStructuredInt(p, "Base");
                string expanded = GetStructuredParam(p, "Expanded");
                string completed = GetStructuredParam(p, "Completed");
                int vertexX = GetStructuredInt(p, "VertexX");
                int maxExponent = GetStructuredInt(p, "MaxExponent");
                int maxValue = GetStructuredInt(p, "maxVal");

                sol.AddStep(
                    "Выделяем полный квадрат в показателе",
                    null,
                    $"{expanded}={completed}",
                    "Преобразуем квадратный трёхчлен к виду −(x − h)² + C, чтобы найти максимальное значение показателя.");

                sol.AddStep(
                    "Находим максимум показателя",
                    null,
                    $"-(x-{vertexX})^2+{maxExponent}\\le {maxExponent}",
                    "Квадрат неотрицателен, поэтому выражение с отрицательным квадратом достигает максимума при x = vertexX.");

                sol.AddStep(
                    "Учитываем монотонность показательной функции",
                    null,
                    $"{aBase}>1",
                    "При основании больше единицы функция a^t возрастает, поэтому максимальному показателю соответствует максимальное значение всей функции.");

                sol.AddStep(
                    "Вычисляем максимальное значение",
                    null,
                    $"y_{{\\text{{max}}}}={aBase}^{{{maxExponent}}}={maxValue}",
                    "Возводим основание в найденную максимальную степень.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем наибольшее значение функции.");

                return sol;
            }

            if (templateId == "exp-func-min-value")
            {
                int c = GetStructuredInt(p, "c");
                int minValue = GetStructuredInt(p, "minVal");

                sol.AddStep(
                    "Преобразуем квадратный трёхчлен",
                    null,
                    $"x^2-2x+{c + 1}=(x-1)^2+{c}",
                    "Выделяем полный квадрат, прибавляя и вычитая единицу.");

                sol.AddStep(
                    "Находим минимальный показатель",
                    null,
                    $"(x-1)^2+{c}\\ge {c}",
                    "Квадрат выражения неотрицателен и достигает нуля при x = 1.");

                sol.AddStep(
                    "Используем возрастание показательной функции",
                    null,
                    $"2^{{(x-1)^2+{c}}}\\ge 2^{c}",
                    "Так как основание 2 больше единицы, минимальному показателю соответствует минимальное значение функции.");

                sol.AddStep(
                    "Вычисляем минимум",
                    null,
                    $"y_{{\\text{{min}}}}=2^{c}={minValue}",
                    "Возводим 2 в минимальный показатель c.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем наименьшее значение функции.");

                return sol;
            }

            if (templateId == "exp-func-range-shift")
            {
                int aBase = GetStructuredInt(p, "aBase");
                int bShift = GetStructuredInt(p, "bShift");

                sol.AddStep(
                    "Определяем свойства показательной части",
                    null,
                    $"a^x={aBase}^x>0",
                    "Для положительного основания, отличного от единицы, значение показательной функции положительно при любом действительном x.");

                sol.AddStep(
                    "Прибавляем постоянное слагаемое",
                    null,
                    $"{aBase}^x+{bShift}>{bShift}",
                    "К положительному значению a^x прибавляем постоянную bShift.");

                sol.AddStep(
                    "Определяем границу множества значений",
                    null,
                    $"y>{bShift}",
                    $"Показательная часть может приближаться к нулю, поэтому bShift является нижней границей, но не достигается.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем множество значений функции как открытый промежуток.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 115. ПОКАЗАТЕЛЬНЫЕ УРАВНЕНИЯ
        // ============================================================

        private static StructuredSolution BuildExponentialEquationSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение показательных уравнений",
                difficulty,
                answer);

            if (templateId == "exp-eq-quadratic-substitution")
            {
                int S = GetStructuredInt(p, "S");
                int P = GetStructuredInt(p, "P");
                int t1 = GetStructuredInt(p, "t1");
                int t2 = GetStructuredInt(p, "t2");
                int r1 = GetStructuredInt(p, "r1");
                int r2 = GetStructuredInt(p, "r2");

                sol.AddStep(
                    "Вводим замену переменной",
                    null,
                    "t=2^x,\\qquad t>0",
                    "Поскольку 4ˣ = (2ˣ)², заменяем 2ˣ новой переменной t.");

                sol.AddStep(
                    "Получаем квадратное уравнение",
                    null,
                    $"t^2-{S}t+{P}=0",
                    "После замены исходное показательное уравнение становится квадратным уравнением относительно t.");

                sol.AddStep(
                    "Находим корни квадратного уравнения",
                    null,
                    $"(t-{t1})(t-{t2})=0",
                    "Разлагаем квадратный трёхчлен на множители и приравниваем каждый множитель к нулю.");

                sol.AddStep(
                    "Возвращаемся к переменной x",
                    null,
                    $"2^x={t1}\\Rightarrow x={r1},\\qquad " +
                    $"2^x={t2}\\Rightarrow x={r2}",
                    "Каждый корень t положителен, поэтому для обоих уравнений можно перейти к равенству показателей степеней с основанием 2.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем оба решения исходного уравнения.");

                return sol;
            }

            if (templateId == "exp-eq-factor-out")
            {
                int x0 = GetStructuredInt(p, "x0");
                int R = GetStructuredInt(p, "R");
                int quotient = GetStructuredInt(p, "quotient");

                sol.AddStep(
                    "Выносим общий множитель",
                    null,
                    "3^{x+2} - 3^x = 3^x(3^2-1)",
                    "Используем правило a^(m+n) = a^m · a^n и выносим 3^x за скобки.");

                sol.AddStep(
                    "Упрощаем скобки",
                    null,
                    $"3^x(9-1)={R}\\Rightarrow 8\\cdot3^x={R}",
                    "Вычисляем разность квадратов в скобках.");

                sol.AddStep(
                    "Выражаем степень",
                    null,
                    $"3^x=\\frac{{{R}}}{{8}}={quotient}",
                    "Делим обе части уравнения на 8.");

                sol.AddStep(
                    "Сравниваем показатели",
                    null,
                    $"3^x=3^{x0}\\Rightarrow x={x0}",
                    "Полученное значение quotient является степенью тройки с показателем x₀, поэтому показатели равны.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем найденное значение x.");

                return sol;
            }

            if (templateId == "exp-eq-same-base")
            {
                int baseA = GetStructuredInt(p, "baseA");
                int m = GetStructuredInt(p, "m");
                int xTarget = GetStructuredInt(p, "xTarget");
                string pwr = GetStructuredParam(p, "pwr");

                sol.AddStep(
                    "Представляем правую часть степенью того же основания",
                    null,
                    $"{baseA}^{{{pwr}}}={baseA}^{{{m}}}",
                    "Правую часть записываем как степень с тем же основанием, используя подобранное значение m.");

                sol.AddStep(
                    "Приравниваем показатели",
                    null,
                    $"{pwr}={m}",
                    $"Поскольку основание {baseA} положительно и не равно единице, степени с одинаковым основанием равны только при равенстве показателей.");

                sol.AddStep(
                    "Решаем линейное уравнение",
                    null,
                    $"x={xTarget}",
                    "Выражение в показателе линейное, поэтому решаем полученное уравнение относительно x.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем корень показательного уравнения.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 116. ПОКАЗАТЕЛЬНЫЕ НЕРАВЕНСТВА
        // ============================================================

        private static StructuredSolution BuildExponentialInequalitySolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение показательных неравенств",
                difficulty,
                answer);

            if (templateId == "exp-ineq-quadratic-substitution")
            {
                string quadratic = GetStructuredParam(p, "quadratic");
                string factored = GetStructuredParam(p, "factored");
                string tBounds = GetStructuredParam(p, "tBounds");
                string originalIneq = GetStructuredParam(p, "originalIneq");

                sol.AddStep(
                    "Вводим замену переменной",
                    null,
                    "t=2^x,\\qquad t>0",
                    "Преобразуем 4ˣ в (2ˣ)² и заменяем 2ˣ переменной t. Значение t всегда положительно.");

                sol.AddStep(
                    "Получаем квадратное неравенство",
                    null,
                    quadratic,
                    "После подстановки исходное показательное неравенство становится квадратным.");

                sol.AddStep(
                    "Решаем квадратное неравенство",
                    null,
                    factored,
                    "Разлагаем квадратный трёхчлен на множители и определяем интервалы, на которых выполняется неравенство.");

                sol.AddStep(
                    "Учитываем условие t > 0",
                    null,
                    tBounds,
                    "Из найденных интервалов исключаем отрицательные значения t и ноль.");

                sol.AddStep(
                    "Возвращаемся к x",
                    null,
                    originalIneq,
                    "Так как функция 2ˣ строго возрастает, переходим от границ по t к границам по x.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем множество решений.");

                return sol;
            }

            if (templateId == "exp-ineq-base-less-than-one")
            {
                int b = GetStructuredInt(p, "b");
                int k = GetStructuredInt(p, "k");
                int rightNum = GetStructuredInt(p, "rightNum");
                int maxBound = GetStructuredInt(p, "maxBound");
                string originalIneq = GetStructuredParam(p, "originalIneq");

                sol.AddStep(
                    "Представляем правую часть через основание 1/2",
                    null,
                    $"{rightNum}=2^{k}=\\left(\\frac12\\right)^{{-{k}}}",
                    "Записываем число справа как степень того же основания, что и в левой части.");

                sol.AddStep(
                    "Используем монотонность показательной функции",
                    null,
                    "0<\\frac12<1",
                    "Показательная функция с основанием между нулём и единицей убывает, поэтому при сравнении степеней знак неравенства меняется.");

                sol.AddStep(
                    "Сравниваем показатели",
                    null,
                    $"x-{b}\\le -{k}",
                    "После приведения обеих частей к основанию 1/2 сравниваем показатели степеней.");

                sol.AddStep(
                    "Находим границу",
                    null,
                    $"x\\le {b}-{k}={maxBound}",
                    "Прибавляем b к обеим частям неравенства.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    $"Записываем решение: x не превосходит {maxBound}.");

                return sol;
            }

            if (templateId == "exp-ineq-base-greater-than-one")
            {
                int pExp = GetStructuredInt(p, "pExp");
                int shift = GetStructuredInt(p, "shift");
                int powVal = GetStructuredInt(p, "powVal");
                int maxBound = GetStructuredInt(p, "maxBound");

                sol.AddStep(
                    "Представляем число справа степенью двойки",
                    null,
                    $"{powVal}=2^{pExp}",
                    "Преобразуем правую часть к основанию, совпадающему с основанием слева.");

                sol.AddStep(
                    "Сравниваем показатели",
                    null,
                    $"2^{{x+{shift}}}\\le2^{{{pExp}}}\\Rightarrow x+{shift}\\le {pExp}",
                    "Функция 2ˣ строго возрастает, поэтому знак неравенства при сравнении показателей сохраняется.");

                sol.AddStep(
                    "Выражаем x",
                    null,
                    $"x\\le {pExp}-{shift}={maxBound}",
                    "Вычитаем shift из обеих частей неравенства.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем множество решений.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 117. ЛОГАРИФМЫ: СВОЙСТВА И ВЫЧИСЛЕНИЯ
        // ============================================================

        private static StructuredSolution BuildLogCalculationSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Вычисление логарифмических выражений",
                difficulty,
                answer);

            if (templateId == "log-calc-main-identity")
            {
                int baseA = GetStructuredInt(p, "baseA");
                int bVal = GetStructuredInt(p, "bVal");
                int baseC = GetStructuredInt(p, "baseC");
                int pwr = GetStructuredInt(p, "pwr");
                int cArg = GetStructuredInt(p, "cArg");
                int ans = GetStructuredInt(p, "ans");

                sol.AddStep(
                    "Применяем основное логарифмическое тождество",
                    null,
                    $"{baseA}^{{\\log_{{{baseA}}}{bVal}}}={bVal}",
                    "Используем тождество a^(logₐ b) = b при a > 0, a ≠ 1 и b > 0.");

                sol.AddStep(
                    "Вычисляем второй логарифм",
                    null,
                    $"\\log_{{{baseC}}}{cArg}={pwr}",
                    $"Поскольку {cArg}={baseC}^{pwr}, логарифм равен {pwr}.");

                sol.AddStep(
                    "Складываем результаты",
                    null,
                    $"{bVal}+{pwr}={ans}",
                    "Подставляем найденные значения и выполняем сложение.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение выражения.");

                return sol;
            }

            if (templateId == "log-calc-difference-rule")
            {
                int baseA = GetStructuredInt(p, "baseA");
                int arg1 = GetStructuredInt(p, "arg1");
                int arg2 = GetStructuredInt(p, "arg2");
                int targetQuotient = GetStructuredInt(p, "targetQuotient");
                int targetExp = GetStructuredInt(p, "targetExp");

                sol.AddStep(
                    "Используем правило разности логарифмов",
                    null,
                    $"\\log_{{{baseA}}}{arg1}-\\log_{{{baseA}}}{arg2}" +
                    $"=\\log_{{{baseA}}}\\frac{{{arg1}}}{{{arg2}}}",
                    "Разность логарифмов с одинаковым основанием равна логарифму частного их аргументов.");

                sol.AddStep(
                    "Вычисляем частное аргументов",
                    null,
                    $"\\frac{{{arg1}}}{{{arg2}}}={targetQuotient}",
                    "Делим аргументы логарифмов.");

                sol.AddStep(
                    "Применяем определение логарифма",
                    null,
                    $"\\log_{{{baseA}}}{targetQuotient}={targetExp}",
                    $"Так как {targetQuotient}={baseA}^{targetExp}, искомый логарифм равен {targetExp}.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем значение выражения.");

                return sol;
            }

            if (templateId == "log-calc-direct-definition")
            {
                int baseDirect = GetStructuredInt(p, "baseDirect");
                int pDirect = GetStructuredInt(p, "pDirect");
                int argDirect = GetStructuredInt(p, "argDirect");

                sol.AddStep(
                    "Вспоминаем определение логарифма",
                    null,
                    $"\\log_{{{baseDirect}}}{argDirect}=p",
                    "Логарифм равен показателю степени, в которую необходимо возвести основание, чтобы получить аргумент.");

                sol.AddStep(
                    "Представляем аргумент степенью основания",
                    null,
                    $"{baseDirect}^{pDirect}={argDirect}",
                    "Проверяем, что аргумент является степенью основания с целым показателем pDirect.");

                sol.AddStep(
                    "Находим логарифм",
                    null,
                    $"\\log_{{{baseDirect}}}{argDirect}={pDirect}",
                    "По определению логарифма показатель степени равен искомому значению.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем числовое значение логарифма.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 118. ЛОГАРИФМИЧЕСКИЕ УРАВНЕНИЯ
        // ============================================================

        private static StructuredSolution BuildLogarithmicEquationSolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение логарифмических уравнений",
                difficulty,
                answer);

            if (templateId == "log-eq-quadratic-substitution")
            {
                int baseA = GetStructuredInt(p, "Base");
                int R1 = GetStructuredInt(p, "R1");
                int R2 = GetStructuredInt(p, "R2");
                int x1 = GetStructuredInt(p, "x1");
                int x2 = GetStructuredInt(p, "x2");
                int sum = GetStructuredInt(p, "sum");
                int product = GetStructuredInt(p, "product");

                sol.AddStep(
                    "Учитываем область допустимых значений",
                    null,
                    "x>0",
                    "Аргумент логарифма должен быть строго положительным.");

                sol.AddStep(
                    "Вводим замену переменной",
                    null,
                    $"t=\\log_{{{baseA}}}x",
                    "Квадрат логарифма превращается в квадрат новой переменной t.");

                sol.AddStep(
                    "Получаем квадратное уравнение",
                    null,
                    $"t^2-{sum}t+{product}=0",
                    "Переписываем уравнение через t и решаем квадратное уравнение.");

                sol.AddStep(
                    "Находим корни t",
                    null,
                    $"t_1={R1},\\qquad t_2={R2}",
                    "Находим значения новой переменной по теореме Виета или разложением на множители.");

                sol.AddStep(
                    "Возвращаемся к x",
                    null,
                    $"x_1={baseA}^{{{R1}}}={x1},\\qquad " +
                    $"x_2={baseA}^{{{R2}}}={x2}",
                    "Из равенства log_base(x) = t получаем x = base^t. Оба результата положительны и допустимы.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем оба корня исходного логарифмического уравнения.");

                return sol;
            }

            if (templateId == "log-eq-sum-with-odz")
            {
                int Base = GetStructuredInt(p, "Base");
                int Shift = GetStructuredInt(p, "Shift");
                int Power = GetStructuredInt(p, "Power");
                int product = GetStructuredInt(p, "product");
                int root1 = GetStructuredInt(p, "Answer");
                int root2 = Shift - root1;

                sol.AddStep(
                    "Записываем ОДЗ",
                    null,
                    $"x>0,\\qquad x-{Shift}>0\\Rightarrow x>{Shift}",
                    "Оба аргумента логарифмов должны быть строго положительными.");

                sol.AddStep(
                    "Объединяем логарифмы",
                    null,
                    $"\\log_{{{Base}}}\\bigl(x(x-{Shift})\\bigr)={Power}",
                    "Сумма логарифмов с одинаковым основанием равна логарифму произведения аргументов.");

                sol.AddStep(
                    "Переходим к уравнению без логарифмов",
                    null,
                    $"x(x-{Shift})={Base}^{Power}={product}",
                    "По определению логарифма приравниваем произведение аргументов к соответствующей степени основания.");

                sol.AddStep(
                    "Решаем квадратное уравнение",
                    null,
                    $"x^2-{Shift}x-{product}=0,\\qquad " +
                    $"x_1={root1},\\quad x_2={root2}",
                    "Находим корни квадратного уравнения. Один корень положителен, другой отрицателен.");

                sol.AddStep(
                    "Проверяем ОДЗ",
                    null,
                    $"x>{Shift}\\Rightarrow x={root1}",
                    $"Корень {root2} не удовлетворяет условию x > {Shift}, поэтому исключаем его.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем единственный допустимый корень.");

                return sol;
            }

            if (templateId == "log-eq-definition")
            {
                int baseDirect = GetStructuredInt(p, "baseDirect");
                int mVal = GetStructuredInt(p, "mVal");
                int bVal = GetStructuredInt(p, "bVal");
                int xAns = GetStructuredInt(p, "xAns");
                int power = (int)Math.Pow(baseDirect, mVal);

                sol.AddStep(
                    "Записываем ОДЗ",
                    null,
                    $"x-{bVal}>0\\Rightarrow x>{bVal}",
                    "Аргумент логарифма должен быть положительным.");

                sol.AddStep(
                    "Переходим к показательной форме",
                    null,
                    $"x-{bVal}={baseDirect}^{mVal}",
                    "По определению логарифма log_base(u) = m равносильно равенству u = base^m.");

                sol.AddStep(
                    "Вычисляем степень",
                    null,
                    $"x-{bVal}={power}",
                    "Вычисляем значение степени основания.");

                sol.AddStep(
                    "Находим x",
                    null,
                    $"x={power}+{bVal}={xAns}",
                    "Прибавляем bVal к обеим частям уравнения.");

                sol.AddStep(
                    "Проверяем ОДЗ",
                    null,
                    $"{xAns}>{bVal}",
                    "Полученное значение больше bVal, поэтому условие x > bVal выполнено.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Записываем корень уравнения.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 119. ЛОГАРИФМИЧЕСКИЕ НЕРАВЕНСТВА
        // ============================================================

        private static StructuredSolution BuildLogarithmicInequalitySolution(
            string templateId,
            Dictionary<string, object> p,
            string difficulty)
        {
            string answer = GetStructuredParam(p, "answer");

            var sol = CreateTemplateSolution(
                templateId,
                "Решение логарифмических неравенств",
                difficulty,
                answer);

            if (templateId == "log-ineq-base-less-than-one")
            {
                int a = GetStructuredInt(p, "a");
                int bPwr = GetStructuredInt(p, "bPwr");
                int maxBound = GetStructuredInt(p, "maxBound");

                sol.AddStep(
                    "Записываем ОДЗ",
                    null,
                    $"x-{a}>0\\Rightarrow x>{a}",
                    "Аргумент логарифма должен быть строго положительным.");

                sol.AddStep(
                    "Учитываем основание логарифма",
                    null,
                    "0<0.5<1",
                    "Логарифмическая функция с основанием между нулём и единицей убывает, поэтому знак неравенства при переходе к аргументам меняется.");

                sol.AddStep(
                    "Переходим к неравенству для аргумента",
                    null,
                    $"x-{a}\\le (0.5)^{{-{bPwr}}}=4",
                    "Вычисляем степень: (0,5)⁻² = 4.");

                sol.AddStep(
                    "Находим верхнюю границу",
                    null,
                    $"x\\le {a}+4={maxBound}",
                    "Прибавляем a к обеим частям.");

                sol.AddStep(
                    "Объединяем с ОДЗ",
                    null,
                    answer,
                    "Пересекаем условие x > a с условием x ≤ maxBound.");

                return sol;
            }

            if (templateId == "log-ineq-base-greater-than-one")
            {
                int a = GetStructuredInt(p, "a");
                int b = GetStructuredInt(p, "b");
                int powVal = GetStructuredInt(p, "powVal");
                int maxBound = GetStructuredInt(p, "maxBound");

                sol.AddStep(
                    "Записываем ОДЗ",
                    null,
                    $"x-{a}>0\\Rightarrow x>{a}",
                    "Аргумент логарифма должен быть положительным.");

                sol.AddStep(
                    "Переходим к неравенству для аргумента",
                    null,
                    $"x-{a}\\le 2^{b}={powVal}",
                    "Поскольку основание 2 больше единицы, знак неравенства сохраняется.");

                sol.AddStep(
                    "Выражаем x",
                    null,
                    $"x\\le {a}+{powVal}={maxBound}",
                    "Прибавляем a к обеим частям неравенства.");

                sol.AddStep(
                    "Учитываем ОДЗ",
                    null,
                    answer,
                    "Пересекаем условие x > a с условием x ≤ maxBound.");

                return sol;
            }

            if (templateId == "log-ineq-simple-strict")
            {
                int bBase = GetStructuredInt(p, "bBase");
                int boundBase = GetStructuredInt(p, "boundBase");

                sol.AddStep(
                    "Определяем монотонность",
                    null,
                    "3>1",
                    "Логарифмическая функция с основанием больше единицы возрастает.");

                sol.AddStep(
                    "Переходим к показательной форме",
                    null,
                    $"\\log_3 x>{bBase}\\Rightarrow x>3^{bBase}",
                    "При основании больше единицы знак строгого неравенства сохраняется.");

                sol.AddStep(
                    "Вычисляем границу",
                    null,
                    $"x>{boundBase}",
                    "Вычисляем степень 3 в правой части.");

                sol.AddStep(
                    "Ответ",
                    null,
                    answer,
                    "Граничное значение не включается, поскольку исходное неравенство строгое.");

                return sol;
            }

            return sol;
        }


        // ============================================================
        // 120–124. ИРРАЦИОНАЛЬНЫЕ УРАВНЕНИЯ
        // ============================================================

        public static StructuredSolution BuildIrrationalEquationSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string templateId = Convert.ToString(p["templateId"]);
            string answer;
            var sol = new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = "Решение иррационального уравнения",
                Difficulty = difficulty
            };

            if (templateId == "irrational-eq-simple-square")
            {
                int c = Convert.ToInt32(p["c"]);
                int x = c * c;

                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    $"\\sqrt{{x}}={c}",
                    "Запишем уравнение с квадратным корнем.");

                sol.AddStep(
                    "Возведение в квадрат",
                    null,
                    $"x={c}^2={x}",
                    "Так как правая часть неотрицательна, возведение в квадрат равносильно исходному уравнению.");

                sol.AddStep(
                    "Проверка",
                    null,
                    $"\\sqrt{{{x}}}={c}",
                    "Подстановка найденного значения подтверждает равенство.");

                answer = x.ToString();
            }
            else if (templateId == "irrational-eq-linear-inner")
            {
                int k = Convert.ToInt32(p["k"]);
                int b = Convert.ToInt32(p["b"]);
                int c = Convert.ToInt32(p["c"]);
                int x0 = Convert.ToInt32(p["x0"]);
                string inner = Convert.ToString(p["inner"]);
                int rhs = c * c - b;

                sol.AddStep(
                    "Исходное уравнение",
                    null,
                    $"\\sqrt{{{inner}}}={c}",
                    "Аргумент квадратного корня должен быть неотрицательным.");

                sol.AddStep(
                    "Возведение в квадрат",
                    null,
                    $"{inner}={c}^2={c * c}",
                    "Обе части неотрицательны, поэтому возведение в квадрат допустимо.");

                sol.AddStep(
                    "Выражение линейной части",
                    null,
                    $"{k}x+({b})={c * c}\\implies {k}x={c * c}-({b})={rhs}",
                    "Перенесём свободное слагаемое в правую часть.");

                sol.AddStep(
                    "Нахождение x",
                    null,
                    $"x=\\frac{{{rhs}}}{{{k}}}={x0}",
                    "Разделим обе части уравнения на коэффициент при x.");

                sol.AddStep(
                    "Проверка",
                    null,
                    $"\\sqrt{{{c * c}}}={c}",
                    "Полученное значение удовлетворяет исходному уравнению.");

                answer = x0.ToString();
            }
            else
            {
                int b = Convert.ToInt32(p["b"]);
                int c = Convert.ToInt32(p["c"]);

                // После возведения в квадрат:
                // x² - (2b + 1)x + (b² - c) = 0.
                int sumRoots = 2 * b + 1;
                int constant = b * b - c;
                int discriminant = sumRoots * sumRoots - 4 * constant;
                int sqrtD = (int)Math.Round(Math.Sqrt(discriminant));

                int root1 = (sumRoots + sqrtD) / 2;
                int root2 = (sumRoots - sqrtD) / 2;
                int valid = Math.Max(root1, root2);
                int extra = Math.Min(root1, root2);

                string constantTerm = constant >= 0
                    ? $"+ {constant}"
                    : $"- {Math.Abs(constant)}";

                string factorValid = valid >= 0
                    ? $"(x-{valid})"
                    : $"(x+{Math.Abs(valid)})";

                string factorExtra = extra >= 0
                    ? $"(x-{extra})"
                    : $"(x+{Math.Abs(extra)})";

                sol.AddStep(
                    "ОДЗ",
                    null,
                    $"x-{b}\\ge 0\\implies x\\ge {b}",
                    "Правая часть исходного уравнения должна быть неотрицательной.");

                sol.AddStep(
                    "Возведение в квадрат",
                    null,
                    $"x+{c}=(x-{b})^2",
                    "Возведём обе части исходного уравнения в квадрат.");

                sol.AddStep(
                    "Преобразование квадратного уравнения",
                    null,
                    $"x^2-{sumRoots}x {constantTerm}=0",
                    "Раскроем скобки и перенесём все слагаемые в левую часть.");

                sol.AddStep(
                    "Разложение на множители",
                    null,
                    $"{factorValid}{factorExtra}=0",
                    "Приравняем каждый множитель к нулю.");

                sol.AddStep(
                    "Получение корней",
                    null,
                    $"x_1={valid},\\quad x_2={extra}",
                    "Получены два кандидата, которые необходимо проверить по ОДЗ.");

                sol.AddStep(
                    "Проверка корней",
                    null,
                    $"x\\ge {b};\\quad {valid}\\ge {b};\\quad {extra}<{b}",
                    $"Корень {valid} удовлетворяет ОДЗ, корень {extra} является посторонним.");

                answer = valid.ToString();
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        // ============================================================
        // 120–124. УРАВНЕНИЯ С ПАРАМЕТРАМИ
        // ============================================================

        public static StructuredSolution BuildParametersSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string templateId = Convert.ToString(p["templateId"]);
            string answer;

            var sol = new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = "Решение уравнения с параметром",
                Difficulty = difficulty
            };

            if (templateId == "parameters-quadratic-single-root")
            {
                int cTerm = Convert.ToInt32(p["cTerm"]);
                int positiveRoot = (int)Math.Round(Math.Sqrt(cTerm));

                sol.AddStep(
                    "Условие единственного корня",
                    null,
                    "D=0",
                    "Квадратное уравнение имеет ровно один действительный корень, когда дискриминант равен нулю.");

                sol.AddStep(
                    "Вычисление дискриминанта",
                    null,
                    $"D=(-2a)^2-4\\cdot1\\cdot{cTerm}=4a^2-{4 * cTerm}",
                    "Подставим коэффициенты квадратного уравнения в формулу дискриминанта.");

                sol.AddStep(
                    "Нахождение параметра",
                    null,
                    $"4a^2-{4 * cTerm}=0\\implies a^2={cTerm}\\implies a=\\pm {positiveRoot}",
                    "Решим полученное уравнение относительно параметра a.");

                sol.AddStep(
                    "Выбор значения по условию",
                    null,
                    $"a={positiveRoot}",
                    "По условию требуется положительное значение параметра.");

                answer = positiveRoot.ToString();
            }
            else if (templateId == "parameters-linear-no-roots")
            {
                int k = Convert.ToInt32(p["k"]);
                int bConst = Convert.ToInt32(p["bConst"]);

                sol.AddStep(
                    "Условие отсутствия корней",
                    null,
                    "0\\cdot x=b,\\quad b\\ne 0",
                    "Линейное уравнение не имеет решений, если коэффициент при x равен нулю, а правая часть ненулевая.");

                sol.AddStep(
                    "Обращение коэффициента в ноль",
                    null,
                    $"{k}-a=0\\implies a={k}",
                    "Приравняем коэффициент при x к нулю.");

                sol.AddStep(
                    "Проверка правой части",
                    null,
                    $"0\\cdot x={bConst},\\quad {bConst}\\ne 0",
                    "Правая часть ненулевая, поэтому уравнение не имеет корней.");

                answer = k.ToString();
            }
            else
            {
                int aBase = Convert.ToInt32(p["aBase"]);

                sol.AddStep(
                    "Условие бесконечного числа корней",
                    null,
                    "0\\cdot x=0",
                    "Линейное уравнение имеет бесконечно много корней, когда обе его части тождественно равны нулю.");

                sol.AddStep(
                    "Обнуление коэффициента",
                    null,
                    $"{aBase}-a=0\\implies a={aBase}",
                    "Приравняем коэффициент при x к нулю.");

                sol.AddStep(
                    "Проверка правой части",
                    null,
                    $"a^2-{aBase * aBase}=0\\quad\\text{{при }}a={aBase}",
                    "Подстановка найденного параметра обращает правую часть в ноль.");

                sol.AddStep(
                    "Вывод",
                    null,
                    "0\\cdot x=0",
                    "Полученное равенство выполняется при любом действительном x.");

                answer = aBase.ToString();
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        private static string FormatIntegerSquareRoot(int n)
        {
            int root = (int)Math.Round(Math.Sqrt(n));
            if (root * root == n)
                return root.ToString();

            int squareFactor = 1;
            for (int i = 2; i * i <= n; i++)
            {
                if (n % (i * i) == 0)
                    squareFactor = i;
            }

            int radicand = n / (squareFactor * squareFactor);

            return squareFactor == 1
                ? $"\\sqrt{{{n}}}"
                : $"{squareFactor}\\sqrt{{{radicand}}}";
        }


        // ============================================================
        // 120–124. МНОГОГРАННИКИ
        // ============================================================

        public static StructuredSolution BuildPolyhedraSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string templateId = Convert.ToString(p["templateId"]);
            string answer;

            var sol = new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = "Решение задачи о многограннике",
                Difficulty = difficulty
            };

            if (templateId == "polyhedra-prism-right-triangle-volume")
            {
                int a = Convert.ToInt32(p["a"]);
                int b = Convert.ToInt32(p["b"]);
                int h = Convert.ToInt32(p["h"]);

                int area = a * b / 2;
                int volume = area * h;

                sol.AddStep(
                    "Площадь основания",
                    null,
                    $"S_{{осн}}=\\frac{{1}}{{2}}\\cdot {a}\\cdot {b}={area}",
                    "Основание призмы — прямоугольный треугольник. Его площадь равна половине произведения катетов.");

                sol.AddStep(
                    "Формула объёма призмы",
                    null,
                    $"V=S_{{осн}}\\cdot h={area}\\cdot {h}={volume}",
                    "Объём призмы равен произведению площади основания на высоту.");

                answer = volume.ToString();
            }
            else if (templateId == "polyhedra-prism-lateral-surface")
            {
                int side = Convert.ToInt32(p["aSide"]);
                int h = Convert.ToInt32(p["h"]);

                int perimeter = 4 * side;
                int area = perimeter * h;

                sol.AddStep(
                    "Периметр основания",
                    null,
                    $"P_{{осн}}=4\\cdot {side}={perimeter}",
                    "Основанием правильной четырёхугольной призмы является квадрат.");

                sol.AddStep(
                    "Площадь боковой поверхности",
                    null,
                    $"S_{{бок}}=P_{{осн}}\\cdot h={perimeter}\\cdot {h}={area}",
                    "Площадь боковой поверхности прямой призмы равна произведению периметра основания на высоту.");

                answer = area.ToString();
            }
            else
            {
                int a = Convert.ToInt32(p["A"]);
                int b = Convert.ToInt32(p["B"]);
                int c = Convert.ToInt32(p["C"]);

                int sumSquares = a * a + b * b + c * c;
                string diagonal = FormatIntegerSquareRoot(sumSquares);

                sol.AddStep(
                    "Формула диагонали",
                    null,
                    "d=\\sqrt{a^2+b^2+c^2}",
                    "Пространственная диагональ прямоугольного параллелепипеда находится по теореме Пифагора.");

                sol.AddStep(
                    "Подстановка измерений",
                    null,
                    $"d=\\sqrt{{{a}^2+{b}^2+{c}^2}}=\\sqrt{{{sumSquares}}}",
                    "Возведём измерения в квадрат и сложим.");

                sol.AddStep(
                    "Вычисление диагонали",
                    null,
                    $"d={diagonal}",
                    "Вычислим квадратный корень и запишем точное значение.");

                answer = diagonal;
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        // ============================================================
        // 120–124. ПЛОЩАДИ ПОВЕРХНОСТЕЙ И ОБЪЁМЫ
        // ============================================================

        public static StructuredSolution BuildVolumesSurfacesSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string templateId = Convert.ToString(p["templateId"]);
            string answer;

            var sol = new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = "Вычисление площади поверхности или объёма тела",
                Difficulty = difficulty
            };

            if (templateId == "volumes-sphere-surface")
            {
                int radius = Convert.ToInt32(p["R"]);
                int result = 4 * radius * radius;

                sol.AddStep(
                    "Формула площади поверхности сферы",
                    null,
                    "S=4\\pi R^2",
                    "Площадь поверхности сферы равна четырём произведениям числа pi на квадрат радиуса.");

                sol.AddStep(
                    "Подстановка радиуса",
                    null,
                    $"S=4\\pi\\cdot {radius}^2={result}\\pi",
                    "Подставим заданный радиус и выполним возведение в квадрат.");

                sol.AddStep(
                    "Ответ с учётом формата",
                    null,
                    $"\\frac{{S}}{{\\pi}}={result}",
                    "По условию требуется записать значение S, делённое на pi.");

                answer = result.ToString();
            }
            else if (templateId == "volumes-cone-volume")
            {
                int radius = Convert.ToInt32(p["r"]);
                int height = Convert.ToInt32(p["h"]);
                int result = radius * radius * height / 3;

                sol.AddStep(
                    "Формула объёма конуса",
                    null,
                    "V=\\frac{1}{3}\\pi r^2h",
                    "Объём конуса составляет треть произведения площади основания на высоту.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"V=\\frac{{1}}{{3}}\\pi\\cdot {radius}^2\\cdot {height}",
                    "Подставим радиус основания и высоту.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"V={result}\\pi",
                    "Выполним арифметические действия.");

                sol.AddStep(
                    "Запись требуемого значения",
                    null,
                    $"\\frac{{V}}{{\\pi}}={result}",
                    "Разделим объём на pi, как требуется в условии.");

                answer = result.ToString();
            }
            else
            {
                int radius = Convert.ToInt32(p["rB"]);
                int height = Convert.ToInt32(p["hB"]);
                int result = radius * radius * height;

                sol.AddStep(
                    "Формула объёма цилиндра",
                    null,
                    "V=\\pi R^2H",
                    "Объём цилиндра равен произведению площади основания на высоту.");

                sol.AddStep(
                    "Подстановка значений",
                    null,
                    $"V=\\pi\\cdot {radius}^2\\cdot {height}",
                    "Подставим радиус основания и высоту.");

                sol.AddStep(
                    "Вычисление",
                    null,
                    $"V={result}\\pi",
                    "Вычислим коэффициент перед pi.");

                sol.AddStep(
                    "Запись требуемого значения",
                    null,
                    $"\\frac{{V}}{{\\pi}}={result}",
                    "По условию требуется записать V, делённое на pi.");

                answer = result.ToString();
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }


        // ============================================================
        // 120–124. КОМБИНАЦИИ ГЕОМЕТРИЧЕСКИХ ТЕЛ
        // ============================================================

        public static StructuredSolution BuildBodyCombinationsSolution(
            Dictionary<string, object> p,
            string difficulty)
        {
            string templateId = Convert.ToString(p["templateId"]);
            string answer;

            var sol = new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = "Решение задачи о комбинации геометрических тел",
                Difficulty = difficulty
            };

            if (templateId == "body-combinations-sphere-cuboid")
            {
                int a = Convert.ToInt32(p["A"]);
                int b = Convert.ToInt32(p["B"]);
                int c = Convert.ToInt32(p["C"]);

                int sumSquares = a * a + b * b + c * c;
                int diameter = (int)Math.Round(Math.Sqrt(sumSquares));

                sol.AddStep(
                    "Связь описанной сферы с параллелепипедом",
                    null,
                    "D=d",
                    "Диаметр сферы, описанной около прямоугольного параллелепипеда, равен его пространственной диагонали.");

                sol.AddStep(
                    "Формула диагонали",
                    null,
                    $"d=\\sqrt{{{a}^2+{b}^2+{c}^2}}=\\sqrt{{{sumSquares}}}",
                    "Применим пространственную теорему Пифагора.");

                sol.AddStep(
                    "Вычисление диаметра",
                    null,
                    $"D=d={diameter}",
                    "Извлечём квадратный корень из полученного числа.");

                answer = diameter.ToString();
            }
            else if (templateId == "body-combinations-prism-in-cylinder")
            {
                int radius = Convert.ToInt32(p["R"]);
                int diagonal = 2 * radius;
                int area = diagonal * diagonal / 2;

                sol.AddStep(
                    "Связь диагонали квадрата с радиусом",
                    null,
                    $"d=2R=2\\cdot {radius}={diagonal}",
                    "Диагональ вписанного в окружность квадрата равна диаметру окружности.");

                sol.AddStep(
                    "Формула площади квадрата",
                    null,
                    "S=\\frac{d^2}{2}",
                    "Площадь квадрата можно вычислить по его диагонали.");

                sol.AddStep(
                    "Вычисление площади",
                    null,
                    $"S=\\frac{{{diagonal}^2}}{{2}}={area}",
                    "Подставим найденную диагональ и вычислим площадь основания призмы.");

                answer = area.ToString();
            }
            else
            {
                int radius = Convert.ToInt32(p["R"]);
                int edge = 2 * radius;
                int volume = edge * edge * edge;

                sol.AddStep(
                    "Нахождение ребра куба",
                    null,
                    $"a=2R=2\\cdot {radius}={edge}",
                    "Если шар вписан в куб, ребро куба равно диаметру шара.");

                sol.AddStep(
                    "Формула объёма куба",
                    null,
                    "V=a^3",
                    "Объём куба равен кубу его ребра.");

                sol.AddStep(
                    "Вычисление объёма",
                    null,
                    $"V={edge}^3={volume}",
                    "Возведём найденное ребро в третью степень.");

                answer = volume.ToString();
            }

            sol.FinalAnswerLatex = answer;
            sol.FinalAnswerPlain = answer;
            return sol;
        }
    }

    // 1. quad-monic: x^2 + bx + c = 0
    public class MonicQuadraticSolutionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "quad-monic";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int b = Convert.ToInt32(p["b"]);
            int c = Convert.ToInt32(p["c"]);
            int d = b * b - 4 * c;
            int x1 = Convert.ToInt32(p["x1"]);
            int x2 = Convert.ToInt32(p["x2"]);
            int minR = Math.Min(x1, x2);
            int maxR = Math.Max(x1, x2);

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Решение квадратного уравнения через дискриминант",
                Difficulty = difficulty,
                FinalAnswerLatex = $"{minR}; {maxR}",
                FinalAnswerPlain = $"{minR}; {maxR}"
            };

            sol.AddStep(
                "Определение коэффициентов",
                "ax^2 + bx + c = 0",
                $"a = 1,\\; b = {b},\\; c = {c}",
                "Коэффициент при x^2 равен 1 (уравнение приведенное)."
            );

            string signC = c >= 0 ? $"- 4 \\cdot 1 \\cdot {c}" : $"- 4 \\cdot 1 \\cdot ({c})";
            sol.AddStep(
                "Вычисление дискриминанта",
                "D = b^2 - 4ac",
                $"D = ({b})^2 {signC} = {d}",
                d > 0 ? $"D = {d} > 0: уравнение имеет два различных действительных корня."
                      : (d == 0 ? "D = 0: уравнение имеет один корень." : "D < 0: действительных корней нет.")
            );

            if (d < 0)
            {
                sol.FinalAnswerLatex = "\\varnothing";
                sol.FinalAnswerPlain = "нет корней";
                return sol;
            }

            int sqrtD = (int)Math.Round(Math.Sqrt(d));
            sol.AddStep(
                "Формула корней квадратного уравнения",
                "x_{1,2} = \\frac{-b \\pm \\sqrt{D}}{2a}",
                $"x_{{1,2}} = \\frac{{-({b}) \\pm \\sqrt{{{d}}}}}{{2 \\cdot 1}} = \\frac{{{-b} \\pm {sqrtD}}}{{2}}"
            );

            sol.AddStep(
                "Вычисление числовых значений корней",
                null,
                $"x_1 = \\frac{{{-b} - {sqrtD}}}{{2}} = {minR},\\quad x_2 = \\frac{{{-b} + {sqrtD}}}{{2}} = {maxR}",
                $"Корни уравнения: x_1 = {minR}, x_2 = {maxR}."
            );

            return sol;
        }
    }

    // 2. quad-non-monic: ax^2 + bx + c = 0
    public class NonMonicQuadraticSolutionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "quad-non-monic";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int a = Convert.ToInt32(p["a"]);
            int b = Convert.ToInt32(p["b"]);
            int c = Convert.ToInt32(p["c"]);
            int d = b * b - 4 * a * c;
            int x1 = Convert.ToInt32(p["x1"]);
            int x2 = Convert.ToInt32(p["x2"]);
            int minR = Math.Min(x1, x2);
            int maxR = Math.Max(x1, x2);

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Решение неприведенного квадратного уравнения",
                Difficulty = difficulty,
                FinalAnswerLatex = $"{minR}; {maxR}",
                FinalAnswerPlain = $"{minR}; {maxR}"
            };

            sol.AddStep(
                "Определение коэффициентов уравнения",
                "ax^2 + bx + c = 0",
                $"a = {a},\\; b = {b},\\; c = {c}"
            );

            string signTerm = (4 * a * c) >= 0 ? $"- {4 * a * c}" : $"+ {Math.Abs(4 * a * c)}";
            sol.AddStep(
                "Вычисление дискриминанта",
                "D = b^2 - 4ac",
                $"D = ({b})^2 - 4 \\cdot {a} \\cdot ({c}) = {b * b} {signTerm} = {d}",
                $"D = {d} > 0: уравнение имеет два корня."
            );

            int sqrtD = (int)Math.Round(Math.Sqrt(d));
            sol.AddStep(
                "Формула корней",
                "x_{1,2} = \\frac{-b \\pm \\sqrt{D}}{2a}",
                $"x_{{1,2}} = \\frac{{-({b}) \\pm {sqrtD}}}{{2 \\cdot {a}}} = \\frac{{{-b} \\pm {sqrtD}}}{{{2 * a}}}"
            );

            sol.AddStep(
                "Нахождение числовых значений",
                null,
                $"x_1 = \\frac{{{-b} - {sqrtD}}}{{{2 * a}}} = {minR},\\quad x_2 = \\frac{{{-b} + {sqrtD}}}{{{2 * a}}} = {maxR}"
            );

            return sol;
        }
    }

    // 3. quad-incomplete-b: ax^2 + bx = 0
    public class IncompleteQuadraticFactorSolutionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "quad-incomplete-b";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int a = Convert.ToInt32(p["a"]);
            int b = Convert.ToInt32(p["b"]);
            int k = Convert.ToInt32(p["k"]);

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Неполное квадратное уравнение: вынесение общего множителя",
                Difficulty = difficulty,
                FinalAnswerLatex = $"0; {k}",
                FinalAnswerPlain = $"0; {k}"
            };

            string inner = b < 0 ? $"{a}x - {Math.Abs(b)}" : $"{a}x + {b}";
            sol.AddStep(
                "Вынесение переменной за скобки",
                "x(ax + b) = 0",
                $"x({inner}) = 0",
                "Свободный член c = 0, уравнение решается факторизацией без дискриминанта."
            );

            sol.AddStep(
                "Расщепление на два линейных уравнения",
                "x = 0 \\quad \\text{или} \\quad ax + b = 0",
                $"x_1 = 0 \\quad \\text{{или}} \\quad {inner} = 0",
                "Произведение равно нулю тогда и только тогда, когда хотя бы один из множителей равен нулю."
            );

            sol.AddStep(
                "Нахождение второго корня",
                $"{a}x = {Math.Abs(b)}",
                $"x_2 = {k}"
            );

            return sol;
        }
    }

    // 4. quad-incomplete-c: ax^2 - c = 0
    public class IncompleteQuadraticSquareSolutionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "quad-incomplete-c";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int r = Convert.ToInt32(p["r"]);
            int cVal = r * r;

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Неполное квадратное уравнение: извлечение корня",
                Difficulty = difficulty,
                FinalAnswerLatex = $"-{r}; {r}",
                FinalAnswerPlain = $"-{r}; {r}"
            };

            sol.AddStep(
                "Перенос свободного члена в правую часть",
                "x^2 = c",
                $"x^2 = {cVal}",
                "Коэффициент b = 0."
            );

            sol.AddStep(
                "Извлечение квадратного корня",
                "x = \\pm \\sqrt{c}",
                $"x = \\pm \\sqrt{{{cVal}}} = \\pm {r}",
                "Уравнение имеет два противоположных корня."
            );

            return sol;
        }
    }

    // 5. vieta-sum-squares: x1^2 + x2^2
    public class VietaSumOfSquaresSolutionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "vieta-sum-squares";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int valP = Convert.ToInt32(p["p"]);
            int valQ = Convert.ToInt32(p["q"]);
            int result = valP * valP - 2 * valQ;

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Теорема Виета: симметрическое выражение суммы квадратов",
                Difficulty = difficulty,
                FinalAnswerLatex = result.ToString(),
                FinalAnswerPlain = result.ToString()
            };

            sol.AddStep(
                "Запись соотношений теоремы Виета",
                "x_1 + x_2 = p,\\quad x_1 x_2 = q",
                $"x_1 + x_2 = {valP},\\quad x_1 x_2 = {valQ}"
            );

            sol.AddStep(
                "Выделение полного квадрата суммы",
                "x_1^2 + x_2^2 = (x_1 + x_2)^2 - 2x_1 x_2",
                "Сводим сумму квадратов к комбинации суммы и произведения корней."
            );

            sol.AddStep(
                "Подстановка числовых значений",
                $"({valP})^2 - 2 \\cdot ({valQ})",
                $"{valP * valP} - {2 * valQ} = {result}"
            );

            return sol;
        }
    }

    // 6. vieta-fraction-sum: 1/x1 + 1/x2
    public class VietaFractionSumSolutionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "vieta-fraction-sum";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int valP = Convert.ToInt32(p["p"]);
            int valQ = Convert.ToInt32(p["q"]);
            int result = valP / valQ;

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Теорема Виета: сумма обратных величин корней",
                Difficulty = difficulty,
                FinalAnswerLatex = result.ToString(),
                FinalAnswerPlain = result.ToString()
            };

            sol.AddStep(
                "Запись соотношений теоремы Виета",
                "x_1 + x_2 = p,\\quad x_1 x_2 = q",
                $"x_1 + x_2 = {valP},\\quad x_1 x_2 = {valQ}"
            );

            sol.AddStep(
                "Приведение суммы дробей к общему знаменателю",
                "\\frac{1}{x_1} + \\frac{1}{x_2} = \\frac{x_1 + x_2}{x_1 x_2}",
                "Числитель — сумма корней, знаменатель — их произведение."
            );

            sol.AddStep(
                "Вычисление значения",
                $"\\frac{{{valP}}}{{{valQ}}}",
                $"\\frac{{{valP}}}{{{valQ}}} = {result}"
            );

            return sol;
        }
    }

    // ----------------------------------------------------------------------
    // Квадратные корни
    // ----------------------------------------------------------------------

    public class RootsMultiplicationDirectBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "roots-multiplication-direct";

        public StructuredSolution Build(
            Dictionary<string, object> parameters,
            string difficulty)
        {
            int a = GetInt(parameters, "a");
            int b = GetInt(parameters, "b");

            int aSquared = a * a;
            int bSquared = b * b;
            int answer = a * b;

            var solution = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Использование свойства арифметического квадратного корня",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            solution.AddStep(
                "Используем свойство квадратного корня",
                @"\sqrt{x^2}=x,\quad x\geq0",
                $@"\sqrt{{{aSquared}}}={a},\quad \sqrt{{{bSquared}}}={b}",
                "Так как a и b положительные, арифметические квадратные корни равны соответствующим положительным значениям."
            );

            solution.AddStep(
                "Перемножаем найденные значения",
                null,
                $@"{a}\cdot {b}={answer}",
                "Подставляем найденные значения и выполняем умножение."
            );

            solution.AddStep(
                "Получаем ответ",
                null,
                $@"\sqrt{{{aSquared}}}\cdot\sqrt{{{bSquared}}}={answer}",
                "Следовательно, точное значение выражения найдено."
            );

            return solution;
        }

        private static int GetInt(
            Dictionary<string, object> parameters,
            string key)
        {
            if (parameters == null || !parameters.ContainsKey(key))
            {
                throw new ArgumentException(
                    $"Для builder 'roots-multiplication-direct' отсутствует параметр '{key}'."
                );
            }

            return Convert.ToInt32(parameters[key]);
        }
    }

    public class RootsLikeRadicalsAddBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "roots-like-radicals-add";

        public StructuredSolution Build(
            Dictionary<string, object> parameters,
            string difficulty)
        {
            int baseRad = GetInt(parameters, "baseRad");
            int k1 = GetInt(parameters, "k1");
            int k2 = GetInt(parameters, "k2");

            int num1 = k1 * k1 * baseRad;
            int num2 = k2 * k2 * baseRad;
            int answerCoeff = k1 + k2;

            string answer = $"{answerCoeff}\\sqrt{{{baseRad}}}";

            var solution = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Вынесение множителей из-под знака корня и сложение подобных радикалов",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            solution.AddStep(
                "Вынесем множитель из-под знака первого корня",
                null,
                $@"\sqrt{{{num1}}}
= \sqrt{{{k1 * k1}\cdot {baseRad}}}
= {k1}\sqrt{{{baseRad}}}",
                "Выделяем полный квадрат под знаком корня."
            );

            solution.AddStep(
                "Вынесем множитель из-под знака второго корня",
                null,
                $@"\sqrt{{{num2}}}
= \sqrt{{{k2 * k2}\cdot {baseRad}}}
= {k2}\sqrt{{{baseRad}}}",
                "Аналогично выносим полный квадрат из второго корня."
            );

            solution.AddStep(
                "Сложим подобные радикалы",
                null,
                $@"{k1}\sqrt{{{baseRad}}}
+ {k2}\sqrt{{{baseRad}}}
= ({k1}+{k2})\sqrt{{{baseRad}}}
= {answer}",
                "Радикалы имеют одинаковую подкоренную часть, поэтому складываем их коэффициенты."
            );

            return solution;
        }

        private static int GetInt(
            Dictionary<string, object> parameters,
            string key)
        {
            if (parameters == null || !parameters.ContainsKey(key))
            {
                throw new ArgumentException(
                    $"Для builder 'roots-like-radicals-add' отсутствует параметр '{key}'."
                );
            }

            return Convert.ToInt32(parameters[key]);
        }
    }

    public class RootsDenominatorRationalizationBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "roots-denominator-rationalization";

        public StructuredSolution Build(
            Dictionary<string, object> parameters,
            string difficulty)
        {
            int rad = GetInt(parameters, "rad");
            int denDiff = GetInt(parameters, "denDiff");
            int mult = GetInt(parameters, "mult");
            int numerator = GetInt(parameters, "numerator");

            string answer = mult == 1
                ? $"\\sqrt{{{rad}}}+1"
                : $"{mult}(\\sqrt{{{rad}}}+1)";

            string multipliedNumerator =
                $"{numerator}(\\sqrt{{{rad}}}+1)";

            string reducedNumerator =
                mult == 1
                    ? $"\\sqrt{{{rad}}}+1"
                    : $"{mult}(\\sqrt{{{rad}}}+1)";

            var solution = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Рационализация знаменателя",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            solution.AddStep(
                "Домножим на сопряжённое выражение",
                $@"\sqrt{{{rad}}}-1
\;\longrightarrow\;
\sqrt{{{rad}}}+1",
                $@"\frac{{{numerator}}}{{\sqrt{{{rad}}}-1}}
\cdot
\frac{{\sqrt{{{rad}}}+1}}{{\sqrt{{{rad}}}+1}}",
                "Чтобы избавиться от иррациональности в знаменателе, домножаем дробь на сопряжённое выражение."
            );

            solution.AddStep(
                "Используем разность квадратов",
                null,
                $@"(\sqrt{{{rad}}}-1)(\sqrt{{{rad}}}+1)
= {rad}-1
= {denDiff}",
                "Применяем формулу (a-b)(a+b)=a²-b²."
            );

            solution.AddStep(
                "Сократим дробь",
                null,
                $@"\frac{{{multipliedNumerator}}}{{{denDiff}}}
= {reducedNumerator}",
                $"Так как {numerator} = {denDiff}\\cdot {mult}, сокращаем общий множитель."
            );

            solution.AddStep(
                "Получаем ответ",
                null,
                $@"\frac{{{numerator}}}{{\sqrt{{{rad}}}-1}}
= {answer}",
                "Знаменатель рационализирован."
            );

            return solution;
        }

        private static int GetInt(
            Dictionary<string, object> parameters,
            string key)
        {
            if (parameters == null || !parameters.ContainsKey(key))
            {
                throw new ArgumentException(
                    $"Для builder 'roots-denominator-rationalization' отсутствует параметр '{key}'."
                );
            }

            return Convert.ToInt32(parameters[key]);
        }
    }

    public class RationalFractionSameDenomAddBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "rational-fraction-same-denom-add";

        public StructuredSolution Build(
            Dictionary<string, object> parameters,
            string difficulty)
        {
            int aNum = GetInt(parameters, "aNum");
            int bNum = GetInt(parameters, "bNum");

            int sum = aNum + bNum;

            string answer = $"\\frac{{{sum}x}}{{x - 3}}";

            var solution = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Сложение рациональных дробей с одинаковыми знаменателями",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            solution.AddStep(
                "Проверяем знаменатели",
                null,
                $@"x-3=x-3",
                "Знаменатели дробей одинаковы, поэтому складываем числители."
            );

            solution.AddStep(
                "Складываем числители",
                null,
                $@"\frac{{{aNum}x}}{{x-3}}+
\frac{{{bNum}x}}{{x-3}}
=
\frac{{{aNum}x+{bNum}x}}{{x-3}}",
                "При одинаковых знаменателях складываем только числители."
            );

            solution.AddStep(
                "Приводим подобные слагаемые",
                null,
                $@"{aNum}x+{bNum}x={sum}x",
                "Складываем коэффициенты при x."
            );

            solution.AddStep(
                "Получаем ответ",
                null,
                $@"\frac{{{aNum}x}}{{x-3}}+
\frac{{{bNum}x}}{{x-3}}
=
{answer}",
                "Записываем результат сложения."
            );

            return solution;
        }

        private static int GetInt(
            Dictionary<string, object> parameters,
            string key)
        {
            if (parameters == null || !parameters.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'rational-fraction-same-denom-add' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(parameters[key]);
        }
    }

    public class RationalFractionDiffSquaresBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "rational-fraction-diff-squares";

        public StructuredSolution Build(
            Dictionary<string, object> parameters,
            string difficulty)
        {
            int k = GetInt(parameters, "k");
            int coeff = GetInt(parameters, "coeff");
            int k2 = k * k;

            string answer = $"\\frac{{{coeff}}}{{x + {k}}}";

            var solution = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Сокращение рациональной дроби с использованием разности квадратов",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            solution.AddStep(
                "Разложим числитель на множители",
                null,
                $@"{coeff}x-{coeff * k}
=
{coeff}(x-{k})",
                "Выносим общий множитель за скобки."
            );

            solution.AddStep(
                "Разложим знаменатель по формуле разности квадратов",
                @"a^2-b^2=(a-b)(a+b)",
                $@"x^2-{k2}
=
(x-{k})(x+{k})",
                "Используем формулу разности квадратов."
            );

            solution.AddStep(
                "Сократим общий множитель",
                null,
                $@"\frac{{{coeff}(x-{k})}}{{(x-{k})(x+{k})}}
=
\frac{{{coeff}}}{{x+{k}}}",
                $"Сокращаем множитель x-{k} при x \\neq {k}."
            );

            solution.AddStep(
                "Получаем ответ",
                null,
                $@"{answer}",
                "Рациональная дробь приведена к сокращённому виду."
            );

            return solution;
        }

        private static int GetInt(
            Dictionary<string, object> parameters,
            string key)
        {
            if (parameters == null || !parameters.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'rational-fraction-diff-squares' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(parameters[key]);
        }
    }

    public class RationalFractionQuadraticReductionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "rational-fraction-quadratic-reduction";

        public StructuredSolution Build(
            Dictionary<string, object> parameters,
            string difficulty)
        {
            int r1 = GetInt(parameters, "r1");
            int r2 = GetInt(parameters, "r2");

            int bCoeff = -(r1 + r2);
            int cTerm = r1 * r2;

            string poly = BuildPolynomial(bCoeff, cTerm);
            string answer = $"x - {r2}";

            var solution = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Разложение квадратного трёхчлена и сокращение рациональной дроби",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            solution.AddStep(
                "Разложим числитель на множители",
                null,
                $@"{poly}=(x-{r1})(x-{r2})",
                "Корни квадратного трёхчлена равны r1 и r2, поэтому применяем разложение на линейные множители."
            );

            solution.AddStep(
                "Запишем исходную дробь",
                null,
                $@"\frac{{(x-{r1})(x-{r2})}}{{x-{r1}}}",
                $"В знаменателе стоит множитель x-{r1}."
            );

            solution.AddStep(
                "Сократим общий множитель",
                null,
                $@"\frac{{(x-{r1})(x-{r2})}}{{x-{r1}}}
=
x-{r2}",
                $"Сокращение возможно при x \\neq {r1}."
            );

            solution.AddStep(
                "Получаем ответ",
                null,
                $@"{answer}",
                "Рациональная дробь сокращена."
            );

            return solution;
        }

        private static string BuildPolynomial(int bCoeff, int cTerm)
        {
            string result = "x^2";

            if (bCoeff < 0)
                result += $" - {Math.Abs(bCoeff)}x";
            else if (bCoeff > 0)
                result += $" + {bCoeff}x";

            if (cTerm < 0)
                result += $" - {Math.Abs(cTerm)}";
            else if (cTerm > 0)
                result += $" + {cTerm}";

            return result;
        }

        private static int GetInt(
            Dictionary<string, object> parameters,
            string key)
        {
            if (parameters == null || !parameters.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'rational-fraction-quadratic-reduction' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(parameters[key]);
        }
    }

    public class PowersMixedBaseReductionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "powers-mixed-base-reduction";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int p1 = GetInt(p, "p1");
            int p2 = GetInt(p, "p2");
            int p3 = GetInt(p, "p3");
            int targetPower = GetInt(p, "targetPower");
            long answer = Convert.ToInt64(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Приведение степеней к общему основанию",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Приведём степени к основанию 2",
                null,
                $@"4=2^2,\quad 8=2^3",
                "Заменяем степени 4 и 8 степенями с основанием 2."
            );

            sol.AddStep(
                "Применяем свойства степеней",
                null,
                $@"\frac{{2^{{{p1}}}\cdot(2^2)^{{{p2}}}}}{{(2^3)^{{{p3}}}}}
=
2^{{{p1}+2\cdot{p2}-3\cdot{p3}}}
=
2^{{{targetPower}}}",
                "При умножении степеней показатели складываются, при возведении степени в степень перемножаются, при делении показатели вычитаются."
            );

            sol.AddStep(
                "Вычисляем степень",
                null,
                $@"2^{{{targetPower}}}={answer}",
                "Получаем числовое значение выражения."
            );

            return sol;
        }

        private static int GetInt(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'powers-mixed-base-reduction' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class PowersSymbolicSimplifyBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "powers-symbolic-simplify";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int a = GetInt(p, "a");
            int b = GetInt(p, "b");
            int c = GetInt(p, "c");
            int d = GetInt(p, "d");
            int resPower = GetInt(p, "resPower");

            string answer = resPower == 1
                ? "x"
                : $"x^{{{resPower}}}";

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Применение свойств степеней",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Возводим степень в степень",
                null,
                $@"(x^{a})^{b}=x^{{{a * b}}}",
                "При возведении степени в степень показатели перемножаются."
            );

            sol.AddStep(
                "Перемножаем степени с одинаковым основанием",
                null,
                $@"x^{{{a * b}}}\cdot x^{c}=x^{{{a * b + c}}}",
                "При умножении степеней с одинаковым основанием показатели складываются."
            );

            sol.AddStep(
                "Делим степени с одинаковым основанием",
                null,
                $@"\frac{{x^{{{a * b + c}}}}}{{x^{d}}}
=
x^{{{a * b + c - d}}}
=
{answer}",
                "При делении степеней с одинаковым основанием показатели вычитаются."
            );

            return sol;
        }

        private static int GetInt(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'powers-symbolic-simplify' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class PowersSameBaseDivisionBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "powers-same-base-division";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int baseNum = GetInt(p, "baseNum");
            int p1 = GetInt(p, "p1");
            int p2 = GetInt(p, "p2");
            int p3 = GetInt(p, "p3");
            int targetPower = GetInt(p, "targetPower");

            long answer = Convert.ToInt64(p["answer"]);

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Деление степеней с одинаковым основанием",
                Difficulty = difficulty,
                FinalAnswerLatex = answer.ToString(),
                FinalAnswerPlain = answer.ToString()
            };

            sol.AddStep(
                "Применяем свойства степеней",
                null,
                $@"\frac{{{baseNum}^{{{p1}}}\cdot{baseNum}^{{{p2}}}}}{{{baseNum}^{{{p3}}}}}
=
{baseNum}^{{{p1}+{p2}-{p3}}}",
                "При умножении показатели складываются, при делении вычитаются."
            );

            sol.AddStep(
                "Вычисляем показатель",
                null,
                $@"{p1}+{p2}-{p3}={targetPower}",
                "Находим итоговый показатель степени."
            );

            sol.AddStep(
                "Вычисляем значение",
                null,
                $@"{baseNum}^{{{targetPower}}}={answer}",
                "Получаем числовой ответ."
            );

            return sol;
        }

        private static int GetInt(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'powers-same-base-division' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class LinearInequalitySignFlipBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "lin-ineq-sign-flip";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int a = GetInt(p, "aBase");
            int b = GetInt(p, "bBase");

            string answer = $"[-{b};+\\infty)";

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Решение линейного неравенства",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Записываем неравенство",
                null,
                $@"-{a}x\leq {a * b}",
                "Рассматриваем исходное линейное неравенство."
            );

            sol.AddStep(
                "Делим на отрицательное число",
                null,
                $@"x\geq -{b}",
                $"При делении на -{a} знак неравенства меняется."
            );

            sol.AddStep(
                "Записываем множество решений",
                null,
                $@"x\in {answer}",
                "Переходим к интервальной записи ответа."
            );

            return sol;
        }

        private static int GetInt(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'lin-ineq-sign-flip' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class LinearInequalitySystemBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "lin-ineq-system";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int lower = GetInt(p, "lower");
            int upper = GetInt(p, "upper");

            string answer = $"[{lower};{upper})";

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Решение системы линейных неравенств",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Решаем первое неравенство",
                null,
                $@"x\geq {lower}",
                "Получаем нижнюю границу решения."
            );

            sol.AddStep(
                "Решаем второе неравенство",
                null,
                $@"x<{upper}",
                "Получаем верхнюю границу решения."
            );

            sol.AddStep(
                "Пересекаем решения",
                null,
                $@"x\in {answer}",
                "Решение системы — пересечение решений обоих неравенств."
            );

            return sol;
        }

        private static int GetInt(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'lin-ineq-system' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class LinearInequalityDoubleBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "lin-ineq-double";

        public StructuredSolution Build(Dictionary<string, object> p, string difficulty)
        {
            int left = GetInt(p, "left");
            int right = GetInt(p, "right");

            string answer = $"({left};{right})";

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Решение двойного линейного неравенства",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Приводим двойное неравенство",
                null,
                $@"0<x-({left})<{right - left}",
                "После деления на положительный коэффициент получаем эквивалентное двойное неравенство."
            );

            sol.AddStep(
                "Изолируем x",
                null,
                $@"{left}<x<{right}",
                "Добавляем к трём частям число, необходимое для выделения x."
            );

            sol.AddStep(
                "Записываем ответ",
                null,
                $@"x\in({left};{right})",
                "Получаем интервал решений."
            );

            return sol;
        }

        private static int GetInt(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'lin-ineq-double' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class InversePropCalcValueBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "inverse-prop-calc-value";

        public StructuredSolution Build(
            Dictionary<string, object> p,
            string difficulty)
        {
            int k = GetInt(p, "k");
            int x = GetInt(p, "x");
            int y = GetInt(p, "y");

            string answer = y.ToString();

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Вычисление значения функции обратной пропорциональности",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Записываем формулу функции",
                @"y=\frac{k}{x}",
                $@"y=\frac{{{k}}}{{{x}}}",
                "Подставляем заданные значения коэффициента и аргумента."
            );

            sol.AddStep(
                "Выполняем деление",
                null,
                $@"y=\frac{{{k}}}{{{x}}}={y}",
                "Вычисляем значение функции."
            );

            return sol;
        }

        private static int GetInt(
            Dictionary<string, object> p,
            string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'inverse-prop-calc-value' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class InversePropFindKBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "inverse-prop-find-k";

        public StructuredSolution Build(
            Dictionary<string, object> p,
            string difficulty)
        {
            int x0 = GetInt(p, "x0");
            int y0 = GetInt(p, "y0");
            int k = GetInt(p, "k");

            string answer = k.ToString();

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Нахождение коэффициента обратной пропорциональности",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Используем формулу функции",
                @"y=\frac{k}{x}",
                $@"{y0}=\frac{{k}}{{{x0}}}",
                "Точка принадлежит графику функции, поэтому её координаты удовлетворяют формуле."
            );

            sol.AddStep(
                "Выразим коэффициент k",
                null,
                $@"k={x0}\cdot({y0})={k}",
                "Умножаем обе части равенства на x."
            );

            return sol;
        }

        private static int GetInt(
            Dictionary<string, object> p,
            string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'inverse-prop-find-k' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }

    public class InversePropIntersectionLineBuilder : ISolutionBuilder
    {
        public string SupportedTemplateId => "inverse-prop-intersection-line";

        public StructuredSolution Build(
            Dictionary<string, object> p,
            string difficulty)
        {
            int kVal = GetInt(p, "kVal");
            int r = GetInt(p, "r");

            string answer = r.ToString();

            var sol = new StructuredSolution
            {
                TemplateId = SupportedTemplateId,
                MethodName = "Нахождение точки пересечения графиков",
                Difficulty = difficulty,
                FinalAnswerLatex = answer,
                FinalAnswerPlain = answer
            };

            sol.AddStep(
                "Приравниваем функции",
                null,
                $@"\frac{{{kVal}}}{{x}}=x",
                "В точке пересечения значения обеих функций совпадают."
            );

            sol.AddStep(
                "Получаем квадратное уравнение",
                null,
                $@"x^2={kVal}\implies x=\pm {r}",
                "Умножаем равенство на x и извлекаем квадратный корень."
            );

            sol.AddStep(
                "Выбираем положительную абсциссу",
                null,
                $@"x={r}",
                "По условию требуется положительная абсцисса."
            );

            return sol;
        }

        private static int GetInt(
            Dictionary<string, object> p,
            string key)
        {
            if (p == null || !p.ContainsKey(key))
                throw new ArgumentException(
                    $"Для builder 'inverse-prop-intersection-line' отсутствует параметр '{key}'."
                );

            return Convert.ToInt32(p[key]);
        }
    }
}