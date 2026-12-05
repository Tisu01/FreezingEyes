using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using OpenCvSharp;

namespace TooltipFreezeOverlay
{
    public sealed class OpenCvDetectionResult
    {
        public System.Drawing.Rectangle Bounds { get; init; } =
            System.Drawing.Rectangle.Empty;

        public double Score { get; init; }

        public bool Found =>
            Bounds != System.Drawing.Rectangle.Empty &&
            Score > 0.0;
    }

    /// <summary>
    /// OpenCV V5.
    ///
    /// Najpierw wykrywa bloki tekstowe, a potem porównuje je
    /// z klatką bazową sprzed pojawienia się tooltipa.
    ///
    /// Najważniejsze cechy:
    /// - wiele wierszy tekstu,
    /// - kolorowe wiersze,
    /// - wspólna lewa krawędź,
    /// - regularność wierszy,
    /// - zmiana względem baseline,
    /// - lekka premia za sensowne otoczenie myszy.
    ///
    /// Kursor NIE musi znajdować się w tooltipie.
    /// </summary>
    public sealed class OpenCvTooltipDetector
    {
        private const int MIN_CHAR_WIDTH = 1;
        private const int MAX_CHAR_WIDTH = 30;

        private const int MIN_CHAR_HEIGHT = 2;
        private const int MAX_CHAR_HEIGHT = 28;

        private const int MAX_CHAR_AREA = 500;

        private const int MIN_ROW_WIDTH = 34;
        private const int MIN_ROW_HEIGHT = 4;
        private const int MAX_ROW_HEIGHT = 36;
        private const int MIN_COMPONENTS_PER_ROW = 3;

        private const int MIN_BLOCK_WIDTH = 90;
        private const int MIN_BLOCK_HEIGHT = 50;
        private const int MIN_ROWS_IN_BLOCK = 3;

        private const int MAX_ROW_VERTICAL_GAP = 44;

        // V5: dużo ciaśniejsza tolerancja kolumn.
        private const int MAX_LEFT_EDGE_DIFFERENCE = 90;

        private const int FINAL_PADDING_LEFT = 24;
        private const int FINAL_PADDING_RIGHT = 48;
        private const int FINAL_PADDING_TOP = 28;
        private const int FINAL_PADDING_BOTTOM = 36;

        private const double MIN_ACCEPTED_SCORE = 0.34;

        // ============================================================
        // PUBLIC API
        // ============================================================

        public Task<OpenCvDetectionResult> FindTooltipAsync(
            System.Drawing.Bitmap screenshot,
            System.Drawing.Bitmap? baselineScreenshot,
            System.Drawing.Point mousePosition)
        {
            if (screenshot == null)
            {
                return Task.FromResult(
                    new OpenCvDetectionResult());
            }

            return Task.Run(
                () => Detect(
                    screenshot,
                    baselineScreenshot,
                    mousePosition));
        }

        // Kompatybilność ze starszym wywołaniem.
        public Task<OpenCvDetectionResult> FindTooltipAsync(
            System.Drawing.Bitmap screenshot,
            System.Drawing.Point mousePosition)
        {
            return FindTooltipAsync(
                screenshot,
                null,
                mousePosition);
        }

        public async Task<System.Drawing.Rectangle>
            FindTooltipBoundsAsync(
                System.Drawing.Bitmap screenshot,
                System.Drawing.Point mousePosition)
        {
            OpenCvDetectionResult result =
                await FindTooltipAsync(
                    screenshot,
                    null,
                    mousePosition);

            return result.Bounds;
        }

        // ============================================================
        // DETEKCJA
        // ============================================================

        private OpenCvDetectionResult Detect(
            System.Drawing.Bitmap screenshot,
            System.Drawing.Bitmap? baselineScreenshot,
            System.Drawing.Point mousePosition)
        {
            try
            {
                using OpenCvSharp.Mat source =
                    BitmapToMat(
                        screenshot);

                if (source.Empty())
                {
                    return new OpenCvDetectionResult();
                }

                using OpenCvSharp.Mat bgr =
                    new OpenCvSharp.Mat();

                OpenCvSharp.Cv2.CvtColor(
                    source,
                    bgr,
                    OpenCvSharp.ColorConversionCodes.BGRA2BGR);

                using OpenCvSharp.Mat hsv =
                    new OpenCvSharp.Mat();

                OpenCvSharp.Cv2.CvtColor(
                    bgr,
                    hsv,
                    OpenCvSharp.ColorConversionCodes.BGR2HSV);

                using OpenCvSharp.Mat gray =
                    new OpenCvSharp.Mat();

                OpenCvSharp.Cv2.CvtColor(
                    bgr,
                    gray,
                    OpenCvSharp.ColorConversionCodes.BGR2GRAY);

                using OpenCvSharp.Mat textMask =
                    BuildTextMask(
                        hsv,
                        gray);

                // Małe domknięcie fragmentów liter.
                using OpenCvSharp.Mat tinyKernel =
                    OpenCvSharp.Cv2.GetStructuringElement(
                        OpenCvSharp.MorphShapes.Rect,
                        new OpenCvSharp.Size(
                            2,
                            2));

                OpenCvSharp.Cv2.MorphologyEx(
                    textMask,
                    textMask,
                    OpenCvSharp.MorphTypes.Close,
                    tinyKernel);

                // ====================================================
                // MASKA RÓŻNICY WZGLĘDEM BASELINE
                // ====================================================

                using OpenCvSharp.Mat changeMask =
                    BuildChangeMask(
                        gray,
                        baselineScreenshot);

                // ====================================================
                // CONNECTED COMPONENTS
                // ====================================================

                using OpenCvSharp.Mat labels =
                    new OpenCvSharp.Mat();

                using OpenCvSharp.Mat stats =
                    new OpenCvSharp.Mat();

                using OpenCvSharp.Mat centroids =
                    new OpenCvSharp.Mat();

                OpenCvSharp.Cv2.ConnectedComponentsWithStats(
                    textMask,
                    labels,
                    stats,
                    centroids);

                List<TextComponent> components =
                    ExtractTextComponents(
                        stats);

                if (components.Count == 0)
                {
                    return new OpenCvDetectionResult();
                }

                List<TextRow> rows =
                    BuildTextRows(
                        components);

                if (rows.Count == 0)
                {
                    return new OpenCvDetectionResult();
                }

                List<TextBlock> blocks =
                    BuildTextBlocks(
                        rows,
                        source.Width,
                        source.Height);

                if (blocks.Count == 0)
                {
                    return new OpenCvDetectionResult();
                }

                TextBlock? bestBlock =
                    null;

                double bestScore =
                    0.0;

                foreach (TextBlock block in blocks)
                {
                    double score =
                        ScoreBlock(
                            block,
                            hsv,
                            gray,
                            changeMask,
                            baselineScreenshot != null,
                            mousePosition,
                            source.Width,
                            source.Height);

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestBlock = block;
                    }
                }

                if (bestBlock == null ||
                    bestScore < MIN_ACCEPTED_SCORE)
                {
                    return new OpenCvDetectionResult();
                }

                System.Drawing.Rectangle finalRect =
                    ExpandBlock(
                        bestBlock.Bounds,
                        source.Width,
                        source.Height);

                return new OpenCvDetectionResult
                {
                    Bounds = finalRect,
                    Score = bestScore
                };
            }
            catch
            {
                return new OpenCvDetectionResult();
            }
        }

        // ============================================================
        // BASELINE / CHANGE MASK
        // ============================================================

        private static OpenCvSharp.Mat BuildChangeMask(
            OpenCvSharp.Mat currentGray,
            System.Drawing.Bitmap? baselineScreenshot)
        {
            OpenCvSharp.Mat result =
                new OpenCvSharp.Mat(
                    currentGray.Rows,
                    currentGray.Cols,
                    OpenCvSharp.MatType.CV_8UC1,
                    OpenCvSharp.Scalar.Black);

            if (baselineScreenshot == null ||
                baselineScreenshot.Width != currentGray.Width ||
                baselineScreenshot.Height != currentGray.Height)
            {
                return result;
            }

            using OpenCvSharp.Mat baselineSource =
                BitmapToMat(
                    baselineScreenshot);

            using OpenCvSharp.Mat baselineGray =
                new OpenCvSharp.Mat();

            OpenCvSharp.Cv2.CvtColor(
                baselineSource,
                baselineGray,
                OpenCvSharp.ColorConversionCodes.BGRA2GRAY);

            using OpenCvSharp.Mat currentBlur =
                new OpenCvSharp.Mat();

            using OpenCvSharp.Mat baselineBlur =
                new OpenCvSharp.Mat();

            OpenCvSharp.Cv2.GaussianBlur(
                currentGray,
                currentBlur,
                new OpenCvSharp.Size(5, 5),
                0);

            OpenCvSharp.Cv2.GaussianBlur(
                baselineGray,
                baselineBlur,
                new OpenCvSharp.Size(5, 5),
                0);

            using OpenCvSharp.Mat diff =
                new OpenCvSharp.Mat();

            OpenCvSharp.Cv2.Absdiff(
                currentBlur,
                baselineBlur,
                diff);

            OpenCvSharp.Cv2.Threshold(
                diff,
                result,
                20,
                255,
                OpenCvSharp.ThresholdTypes.Binary);

            using OpenCvSharp.Mat closeKernel =
                OpenCvSharp.Cv2.GetStructuringElement(
                    OpenCvSharp.MorphShapes.Rect,
                    new OpenCvSharp.Size(5, 5));

            OpenCvSharp.Cv2.MorphologyEx(
                result,
                result,
                OpenCvSharp.MorphTypes.Close,
                closeKernel,
                iterations: 2);

            using OpenCvSharp.Mat dilateKernel =
                OpenCvSharp.Cv2.GetStructuringElement(
                    OpenCvSharp.MorphShapes.Rect,
                    new OpenCvSharp.Size(3, 3));

            OpenCvSharp.Cv2.Dilate(
                result,
                result,
                dilateKernel,
                iterations: 1);

            return result;
        }

        // ============================================================
        // MASKA TEKSTU
        // ============================================================

        private static OpenCvSharp.Mat BuildTextMask(
            OpenCvSharp.Mat hsv,
            OpenCvSharp.Mat gray)
        {
            OpenCvSharp.Mat finalMask =
                new OpenCvSharp.Mat(
                    hsv.Rows,
                    hsv.Cols,
                    OpenCvSharp.MatType.CV_8UC1,
                    OpenCvSharp.Scalar.Black);

            using OpenCvSharp.Mat brightMask =
                new OpenCvSharp.Mat();

            OpenCvSharp.Cv2.Threshold(
                gray,
                brightMask,
                140,
                255,
                OpenCvSharp.ThresholdTypes.Binary);

            OpenCvSharp.Cv2.BitwiseOr(
                finalMask,
                brightMask,
                finalMask);

            using OpenCvSharp.Mat colorMask =
                new OpenCvSharp.Mat();

            OpenCvSharp.Cv2.InRange(
                hsv,
                new OpenCvSharp.Scalar(
                    0,
                    55,
                    85),
                new OpenCvSharp.Scalar(
                    179,
                    255,
                    255),
                colorMask);

            OpenCvSharp.Cv2.BitwiseOr(
                finalMask,
                colorMask,
                finalMask);

            return finalMask;
        }

        // ============================================================
        // ELEMENTY TEKSTU
        // ============================================================

        private static List<TextComponent>
            ExtractTextComponents(
                OpenCvSharp.Mat stats)
        {
            List<TextComponent> result =
                new List<TextComponent>();

            for (int i = 1;
                 i < stats.Rows;
                 i++)
            {
                int x =
                    stats.At<int>(
                        i,
                        (int)OpenCvSharp.ConnectedComponentsTypes.Left);

                int y =
                    stats.At<int>(
                        i,
                        (int)OpenCvSharp.ConnectedComponentsTypes.Top);

                int width =
                    stats.At<int>(
                        i,
                        (int)OpenCvSharp.ConnectedComponentsTypes.Width);

                int height =
                    stats.At<int>(
                        i,
                        (int)OpenCvSharp.ConnectedComponentsTypes.Height);

                int area =
                    stats.At<int>(
                        i,
                        (int)OpenCvSharp.ConnectedComponentsTypes.Area);

                if (width < MIN_CHAR_WIDTH ||
                    width > MAX_CHAR_WIDTH)
                {
                    continue;
                }

                if (height < MIN_CHAR_HEIGHT ||
                    height > MAX_CHAR_HEIGHT)
                {
                    continue;
                }

                if (area > MAX_CHAR_AREA)
                {
                    continue;
                }

                double aspect =
                    width /
                    (double)Math.Max(
                        1,
                        height);

                if (aspect > 4.0)
                {
                    continue;
                }

                result.Add(
                    new TextComponent
                    {
                        Bounds =
                            new System.Drawing.Rectangle(
                                x,
                                y,
                                width,
                                height)
                    });
            }

            return result;
        }

        // ============================================================
        // ELEMENTY -> WIERSZE
        // ============================================================

        private static List<TextRow> BuildTextRows(
            List<TextComponent> components)
        {
            List<TextComponent> sorted =
                components
                .OrderBy(
                    c => c.CenterY)
                .ThenBy(
                    c => c.Bounds.Left)
                .ToList();

            List<TextRow> rows =
                new List<TextRow>();

            foreach (TextComponent component in sorted)
            {
                TextRow? bestRow =
                    null;

                double bestDifference =
                    double.MaxValue;

                foreach (TextRow row in rows)
                {
                    double verticalDifference =
                        Math.Abs(
                            component.CenterY -
                            row.CenterY);

                    double allowedDifference =
                        Math.Max(
                            4.0,
                            Math.Min(
                                11.0,
                                Math.Max(
                                    component.Bounds.Height,
                                    row.AverageHeight)
                                * 0.70));

                    if (verticalDifference >
                        allowedDifference)
                    {
                        continue;
                    }

                    int horizontalDistance =
                        HorizontalDistance(
                            row.Bounds,
                            component.Bounds);

                    if (horizontalDistance > 90)
                    {
                        continue;
                    }

                    if (verticalDifference <
                        bestDifference)
                    {
                        bestDifference =
                            verticalDifference;

                        bestRow =
                            row;
                    }
                }

                if (bestRow == null)
                {
                    TextRow newRow =
                        new TextRow();

                    newRow.Components.Add(
                        component);

                    newRow.Recalculate();

                    rows.Add(
                        newRow);
                }
                else
                {
                    bestRow.Components.Add(
                        component);

                    bestRow.Recalculate();
                }
            }

            return rows
                .Where(
                    row =>
                    {
                        row.Recalculate();

                        if (row.Components.Count <
                            MIN_COMPONENTS_PER_ROW)
                        {
                            return false;
                        }

                        if (row.Bounds.Width <
                            MIN_ROW_WIDTH)
                        {
                            return false;
                        }

                        if (row.Bounds.Height <
                                MIN_ROW_HEIGHT ||
                            row.Bounds.Height >
                                MAX_ROW_HEIGHT)
                        {
                            return false;
                        }

                        double density =
                            row.Components.Count /
                            (double)Math.Max(
                                1,
                                row.Bounds.Width);

                        return density >= 0.022;
                    })
                .OrderBy(
                    r => r.Bounds.Top)
                .ToList();
        }

        // ============================================================
        // WIERSZE -> BLOKI
        // ============================================================

        private static List<TextBlock> BuildTextBlocks(
            List<TextRow> rows,
            int imageWidth,
            int imageHeight)
        {
            List<TextBlock> blocks =
                new List<TextBlock>();

            foreach (TextRow row in rows)
            {
                TextBlock? bestBlock =
                    null;

                double bestConnection =
                    double.MaxValue;

                foreach (TextBlock block in blocks)
                {
                    int verticalGap =
                        VerticalDistance(
                            block.Bounds,
                            row.Bounds);

                    if (verticalGap >
                        MAX_ROW_VERTICAL_GAP)
                    {
                        continue;
                    }

                    int leftDifference =
                        Math.Abs(
                            block.MedianLeft -
                            row.Bounds.Left);

                    int overlap =
                        HorizontalOverlap(
                            block.Bounds,
                            row.Bounds);

                    int minWidth =
                        Math.Min(
                            block.Bounds.Width,
                            row.Bounds.Width);

                    double overlapRatio =
                        minWidth <= 0
                            ? 0.0
                            : overlap /
                              (double)minWidth;

                    // V5: nie łączymy sąsiednich kolumn tylko dlatego,
                    // że są blisko siebie.
                    if (leftDifference >
                            MAX_LEFT_EDGE_DIFFERENCE &&
                        overlapRatio < 0.35)
                    {
                        continue;
                    }

                    double connection =
                        verticalGap +
                        leftDifference * 0.30 -
                        overlapRatio * 15.0;

                    if (connection <
                        bestConnection)
                    {
                        bestConnection =
                            connection;

                        bestBlock =
                            block;
                    }
                }

                if (bestBlock == null)
                {
                    TextBlock block =
                        new TextBlock();

                    block.Rows.Add(
                        row);

                    block.Recalculate();

                    blocks.Add(
                        block);
                }
                else
                {
                    bestBlock.Rows.Add(
                        row);

                    bestBlock.Recalculate();
                }
            }

            // Drugie łączenie, ale już bardzo ostrożne.
            bool merged;

            do
            {
                merged = false;

                for (int i = 0;
                     i < blocks.Count &&
                     !merged;
                     i++)
                {
                    for (int j = i + 1;
                         j < blocks.Count;
                         j++)
                    {
                        if (!ShouldMergeBlocks(
                                blocks[i],
                                blocks[j]))
                        {
                            continue;
                        }

                        blocks[i]
                            .Rows
                            .AddRange(
                                blocks[j].Rows);

                        blocks[i]
                            .Recalculate();

                        blocks.RemoveAt(
                            j);

                        merged = true;

                        break;
                    }
                }
            }
            while (merged);

            return blocks
                .Where(
                    block =>
                    {
                        block.Recalculate();

                        if (block.Rows.Count <
                            MIN_ROWS_IN_BLOCK)
                        {
                            return false;
                        }

                        if (block.Bounds.Width <
                                MIN_BLOCK_WIDTH ||
                            block.Bounds.Height <
                                MIN_BLOCK_HEIGHT)
                        {
                            return false;
                        }

                        if (block.Bounds.Width >
                            imageWidth * 0.86)
                        {
                            return false;
                        }

                        if (block.Bounds.Height >
                            imageHeight * 0.92)
                        {
                            return false;
                        }

                        return true;
                    })
                .ToList();
        }

        private static bool ShouldMergeBlocks(
            TextBlock a,
            TextBlock b)
        {
            int verticalGap =
                VerticalDistance(
                    a.Bounds,
                    b.Bounds);

            if (verticalGap > 46)
            {
                return false;
            }

            int leftDifference =
                Math.Abs(
                    a.MedianLeft -
                    b.MedianLeft);

            int overlap =
                HorizontalOverlap(
                    a.Bounds,
                    b.Bounds);

            int minWidth =
                Math.Min(
                    a.Bounds.Width,
                    b.Bounds.Width);

            double overlapRatio =
                minWidth <= 0
                    ? 0.0
                    : overlap /
                      (double)minWidth;

            // Kluczowe dla czatu + tooltipa:
            // bloki z kompletnie inną lewą krawędzią zostają osobno.
            if (leftDifference > 80 &&
                overlapRatio < 0.45)
            {
                return false;
            }

            return true;
        }

        // ============================================================
        // SCORE
        // ============================================================

        private static double ScoreBlock(
            TextBlock block,
            OpenCvSharp.Mat hsv,
            OpenCvSharp.Mat gray,
            OpenCvSharp.Mat changeMask,
            bool hasBaseline,
            System.Drawing.Point mousePosition,
            int imageWidth,
            int imageHeight)
        {
            double rowScore =
                CalculateRowCountScore(
                    block.Rows.Count);

            double changeScore =
                hasBaseline
                    ? CalculateChangeScore(
                        changeMask,
                        block.Bounds)
                    : 0.40;

            double coloredRowsScore =
                CalculateColoredRowsScore(
                    block,
                    hsv);

            double alignmentScore =
                CalculateLeftAlignmentScore(
                    block);

            double regularityScore =
                CalculateRowRegularity(
                    block);

            double darknessScore =
                CalculateDarkness(
                    gray,
                    block.Bounds);

            double mouseScore =
                CalculateMouseNeighbourhoodScore(
                    block.Bounds,
                    mousePosition);

            int componentCount =
                block.Rows.Sum(
                    r => r.Components.Count);

            double componentScore =
                Math.Clamp(
                    componentCount /
                    100.0,
                    0.0,
                    1.0);

            double score =
                rowScore * 0.24 +
                changeScore * 0.28 +
                coloredRowsScore * 0.18 +
                alignmentScore * 0.12 +
                regularityScore * 0.07 +
                componentScore * 0.04 +
                darknessScore * 0.03 +
                mouseScore * 0.04;

            if (block.Rows.Count >= 8)
            {
                score += 0.05;
            }

            if (block.Rows.Count >= 12)
            {
                score += 0.04;
            }

            // Duży, stary blok tekstowy (np. chat) traci punkty.
            if (hasBaseline &&
                changeScore < 0.18 &&
                block.Rows.Count >= 6)
            {
                score -= 0.18;
            }

            // Kursor w środku nie jest zaletą.
            if (block.Bounds.Contains(
                    mousePosition))
            {
                score -= 0.03;
            }

            return Math.Clamp(
                score,
                0.0,
                1.0);
        }

        private static double CalculateChangeScore(
            OpenCvSharp.Mat changeMask,
            System.Drawing.Rectangle rect)
        {
            System.Drawing.Rectangle expanded =
                System.Drawing.Rectangle.Inflate(
                    rect,
                    18,
                    14);

            OpenCvSharp.Rect roi =
                ClampToMat(
                    expanded,
                    changeMask.Width,
                    changeMask.Height);

            if (roi.Width <= 0 ||
                roi.Height <= 0)
            {
                return 0.0;
            }

            using OpenCvSharp.Mat part =
                new OpenCvSharp.Mat(
                    changeMask,
                    roi);

            int changed =
                OpenCvSharp.Cv2.CountNonZero(
                    part);

            double area =
                roi.Width *
                (double)roi.Height;

            if (area <= 0)
            {
                return 0.0;
            }

            double ratio =
                changed /
                area;

            if (ratio < 0.008)
            {
                return 0.02;
            }

            if (ratio < 0.025)
            {
                return 0.22;
            }

            if (ratio < 0.055)
            {
                return 0.55;
            }

            if (ratio < 0.11)
            {
                return 0.82;
            }

            return 1.0;
        }

        private static double CalculateLeftAlignmentScore(
            TextBlock block)
        {
            if (block.Rows.Count <= 1)
            {
                return 0.0;
            }

            double median =
                block.MedianLeft;

            double averageDeviation =
                block.Rows
                .Average(
                    r =>
                    Math.Abs(
                        r.Bounds.Left -
                        median));

            return
                1.0 -
                Math.Clamp(
                    averageDeviation /
                    75.0,
                    0.0,
                    1.0);
        }

        private static double CalculateRowCountScore(
            int rows)
        {
            if (rows <= 2) return 0.05;
            if (rows == 3) return 0.22;
            if (rows == 4) return 0.40;
            if (rows == 5) return 0.57;
            if (rows == 6) return 0.70;
            if (rows == 7) return 0.80;
            if (rows == 8) return 0.88;
            if (rows == 9) return 0.93;
            if (rows == 10) return 0.97;

            return 1.0;
        }

        private static double CalculateRowRegularity(
            TextBlock block)
        {
            if (block.Rows.Count < 3)
            {
                return 0.20;
            }

            List<TextRow> rows =
                block.Rows
                .OrderBy(
                    r => r.CenterY)
                .ToList();

            List<double> gaps =
                new List<double>();

            for (int i = 1;
                 i < rows.Count;
                 i++)
            {
                double gap =
                    rows[i].CenterY -
                    rows[i - 1].CenterY;

                if (gap > 0 &&
                    gap < 90)
                {
                    gaps.Add(
                        gap);
                }
            }

            if (gaps.Count < 2)
            {
                return 0.25;
            }

            double average =
                gaps.Average();

            double variance =
                gaps
                .Select(
                    x =>
                    (x - average) *
                    (x - average))
                .Average();

            double std =
                Math.Sqrt(
                    variance);

            double normalized =
                std /
                Math.Max(
                    1.0,
                    average);

            return
                1.0 -
                Math.Clamp(
                    normalized /
                    0.90,
                    0.0,
                    1.0);
        }

        private static double CalculateColoredRowsScore(
            TextBlock block,
            OpenCvSharp.Mat hsv)
        {
            int coloredRows =
                0;

            foreach (TextRow row in block.Rows)
            {
                OpenCvSharp.Rect roi =
                    ClampToMat(
                        row.Bounds,
                        hsv.Width,
                        hsv.Height);

                if (roi.Width <= 0 ||
                    roi.Height <= 0)
                {
                    continue;
                }

                using OpenCvSharp.Mat rowHsv =
                    new OpenCvSharp.Mat(
                        hsv,
                        roi);

                using OpenCvSharp.Mat mask =
                    new OpenCvSharp.Mat();

                OpenCvSharp.Cv2.InRange(
                    rowHsv,
                    new OpenCvSharp.Scalar(
                        0,
                        55,
                        90),
                    new OpenCvSharp.Scalar(
                        179,
                        255,
                        255),
                    mask);

                if (OpenCvSharp.Cv2.CountNonZero(
                        mask) >= 7)
                {
                    coloredRows++;
                }
            }

            if (block.Rows.Count == 0)
            {
                return 0.0;
            }

            double ratio =
                coloredRows /
                (double)block.Rows.Count;

            double countScore =
                Math.Clamp(
                    coloredRows /
                    8.0,
                    0.0,
                    1.0);

            return
                ratio * 0.45 +
                countScore * 0.55;
        }

        private static double CalculateDarkness(
            OpenCvSharp.Mat gray,
            System.Drawing.Rectangle rect)
        {
            OpenCvSharp.Rect roi =
                ClampToMat(
                    rect,
                    gray.Width,
                    gray.Height);

            if (roi.Width <= 0 ||
                roi.Height <= 0)
            {
                return 0.0;
            }

            using OpenCvSharp.Mat part =
                new OpenCvSharp.Mat(
                    gray,
                    roi);

            double brightness =
                OpenCvSharp.Cv2.Mean(
                    part).Val0;

            if (brightness <= 70) return 1.0;
            if (brightness <= 105) return 0.82;
            if (brightness <= 145) return 0.52;
            if (brightness <= 185) return 0.22;

            return 0.05;
        }

        private static double CalculateMouseNeighbourhoodScore(
            System.Drawing.Rectangle rect,
            System.Drawing.Point mouse)
        {
            int distance =
                DistancePointToRectangle(
                    mouse,
                    rect);

            if (distance == 0) return 0.12;
            if (distance <= 35) return 0.40;
            if (distance <= 80) return 0.72;
            if (distance <= 320) return 1.0;

            if (distance <= 520)
            {
                double t =
                    (distance - 320.0) /
                    200.0;

                return
                    1.0 -
                    t * 0.35;
            }

            if (distance <= 800)
            {
                double t =
                    (distance - 520.0) /
                    280.0;

                return
                    0.65 -
                    t * 0.50;
            }

            return 0.05;
        }

        // ============================================================
        // FINALNY RECTANGLE
        // ============================================================

        private static System.Drawing.Rectangle ExpandBlock(
            System.Drawing.Rectangle rect,
            int width,
            int height)
        {
            int left =
                Math.Max(
                    0,
                    rect.Left -
                    FINAL_PADDING_LEFT);

            int top =
                Math.Max(
                    0,
                    rect.Top -
                    FINAL_PADDING_TOP);

            int right =
                Math.Min(
                    width,
                    rect.Right +
                    FINAL_PADDING_RIGHT);

            int bottom =
                Math.Min(
                    height,
                    rect.Bottom +
                    FINAL_PADDING_BOTTOM);

            if (right <= left ||
                bottom <= top)
            {
                return rect;
            }

            return System.Drawing.Rectangle.FromLTRB(
                left,
                top,
                right,
                bottom);
        }

        // ============================================================
        // GEOMETRIA
        // ============================================================

        private static int DistancePointToRectangle(
            System.Drawing.Point point,
            System.Drawing.Rectangle rect)
        {
            int dx = 0;

            if (point.X < rect.Left)
            {
                dx =
                    rect.Left -
                    point.X;
            }
            else if (point.X > rect.Right)
            {
                dx =
                    point.X -
                    rect.Right;
            }

            int dy = 0;

            if (point.Y < rect.Top)
            {
                dy =
                    rect.Top -
                    point.Y;
            }
            else if (point.Y > rect.Bottom)
            {
                dy =
                    point.Y -
                    rect.Bottom;
            }

            return (int)Math.Sqrt(
                dx * (double)dx +
                dy * (double)dy);
        }

        private static int HorizontalDistance(
            System.Drawing.Rectangle a,
            System.Drawing.Rectangle b)
        {
            if (a.Right < b.Left)
            {
                return
                    b.Left -
                    a.Right;
            }

            if (b.Right < a.Left)
            {
                return
                    a.Left -
                    b.Right;
            }

            return 0;
        }

        private static int VerticalDistance(
            System.Drawing.Rectangle a,
            System.Drawing.Rectangle b)
        {
            if (a.Bottom < b.Top)
            {
                return
                    b.Top -
                    a.Bottom;
            }

            if (b.Bottom < a.Top)
            {
                return
                    a.Top -
                    b.Bottom;
            }

            return 0;
        }

        private static int HorizontalOverlap(
            System.Drawing.Rectangle a,
            System.Drawing.Rectangle b)
        {
            return Math.Max(
                0,
                Math.Min(
                    a.Right,
                    b.Right) -
                Math.Max(
                    a.Left,
                    b.Left));
        }

        private static OpenCvSharp.Rect ClampToMat(
            System.Drawing.Rectangle rect,
            int width,
            int height)
        {
            int left =
                Math.Clamp(
                    rect.Left,
                    0,
                    width);

            int top =
                Math.Clamp(
                    rect.Top,
                    0,
                    height);

            int right =
                Math.Clamp(
                    rect.Right,
                    0,
                    width);

            int bottom =
                Math.Clamp(
                    rect.Bottom,
                    0,
                    height);

            if (right <= left ||
                bottom <= top)
            {
                return new OpenCvSharp.Rect(
                    0,
                    0,
                    0,
                    0);
            }

            return new OpenCvSharp.Rect(
                left,
                top,
                right - left,
                bottom - top);
        }

        // ============================================================
        // BITMAP -> MAT
        // ============================================================

        private static OpenCvSharp.Mat BitmapToMat(
            System.Drawing.Bitmap source)
        {
            System.Drawing.Bitmap? converted =
                null;

            System.Drawing.Bitmap bitmap;

            if (source.PixelFormat ==
                PixelFormat.Format32bppArgb)
            {
                bitmap =
                    source;
            }
            else
            {
                converted =
                    new System.Drawing.Bitmap(
                        source.Width,
                        source.Height,
                        PixelFormat.Format32bppArgb);

                using System.Drawing.Graphics g =
                    System.Drawing.Graphics.FromImage(
                        converted);

                g.DrawImageUnscaled(
                    source,
                    0,
                    0);

                bitmap =
                    converted;
            }

            System.Drawing.Rectangle bounds =
                new System.Drawing.Rectangle(
                    0,
                    0,
                    bitmap.Width,
                    bitmap.Height);

            BitmapData? data =
                null;

            try
            {
                data =
                    bitmap.LockBits(
                        bounds,
                        ImageLockMode.ReadOnly,
                        PixelFormat.Format32bppArgb);

                OpenCvSharp.Mat mat =
                    new OpenCvSharp.Mat(
                        bitmap.Height,
                        bitmap.Width,
                        OpenCvSharp.MatType.CV_8UC4);

                int rowBytes =
                    bitmap.Width * 4;

                int sourceStride =
                    Math.Abs(
                        data.Stride);

                int destinationStride =
                    (int)mat.Step();

                byte[] row =
                    new byte[rowBytes];

                for (int y = 0;
                     y < bitmap.Height;
                     y++)
                {
                    IntPtr sourcePtr;

                    if (data.Stride >= 0)
                    {
                        sourcePtr =
                            IntPtr.Add(
                                data.Scan0,
                                y * sourceStride);
                    }
                    else
                    {
                        sourcePtr =
                            IntPtr.Add(
                                data.Scan0,
                                (bitmap.Height - 1 - y) *
                                sourceStride);
                    }

                    Marshal.Copy(
                        sourcePtr,
                        row,
                        0,
                        rowBytes);

                    IntPtr destinationPtr =
                        IntPtr.Add(
                            mat.Data,
                            y * destinationStride);

                    Marshal.Copy(
                        row,
                        0,
                        destinationPtr,
                        rowBytes);
                }

                return mat;
            }
            finally
            {
                if (data != null)
                {
                    bitmap.UnlockBits(
                        data);
                }

                converted?.Dispose();
            }
        }

        // ============================================================
        // KLASY
        // ============================================================

        private sealed class TextComponent
        {
            public System.Drawing.Rectangle Bounds
            {
                get;
                init;
            }

            public double CenterY =>
                Bounds.Top +
                Bounds.Height / 2.0;
        }

        private sealed class TextRow
        {
            public List<TextComponent> Components
            {
                get;
            } =
            new List<TextComponent>();

            public System.Drawing.Rectangle Bounds
            {
                get;
                private set;
            } =
            System.Drawing.Rectangle.Empty;

            public double CenterY
            {
                get;
                private set;
            }

            public double AverageHeight
            {
                get;
                private set;
            }

            public void Recalculate()
            {
                if (Components.Count == 0)
                {
                    Bounds =
                        System.Drawing.Rectangle.Empty;

                    CenterY = 0;
                    AverageHeight = 0;

                    return;
                }

                System.Drawing.Rectangle bounds =
                    Components[0].Bounds;

                foreach (TextComponent component
                         in Components.Skip(1))
                {
                    bounds =
                        System.Drawing.Rectangle.Union(
                            bounds,
                            component.Bounds);
                }

                Bounds = bounds;

                CenterY =
                    Components.Average(
                        c => c.CenterY);

                AverageHeight =
                    Components.Average(
                        c =>
                        (double)c.Bounds.Height);
            }
        }

        private sealed class TextBlock
        {
            public List<TextRow> Rows
            {
                get;
            } =
            new List<TextRow>();

            public System.Drawing.Rectangle Bounds
            {
                get;
                private set;
            } =
            System.Drawing.Rectangle.Empty;

            public int MedianLeft
            {
                get;
                private set;
            }

            public void Recalculate()
            {
                if (Rows.Count == 0)
                {
                    Bounds =
                        System.Drawing.Rectangle.Empty;

                    MedianLeft = 0;

                    return;
                }

                System.Drawing.Rectangle bounds =
                    Rows[0].Bounds;

                foreach (TextRow row
                         in Rows.Skip(1))
                {
                    bounds =
                        System.Drawing.Rectangle.Union(
                            bounds,
                            row.Bounds);
                }

                Bounds = bounds;

                int[] lefts =
                    Rows
                    .Select(
                        r => r.Bounds.Left)
                    .OrderBy(
                        x => x)
                    .ToArray();

                MedianLeft =
                    lefts[
                        lefts.Length / 2];
            }
        }
    }
}