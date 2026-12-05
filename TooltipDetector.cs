using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace TooltipFreezeOverlay
{
    /// <summary>
    /// Heurystyczny detektor tooltipów / paneli informacyjnych.
    ///
    /// Wykrywa skupiska tekstu oraz zmian obrazu,
    /// wybiera najlepszego kandydata,
    /// a następnie dodaje niezależny padding z każdej strony.
    ///
    /// Maksymalna szerokość końcowego wycinka:
    /// 570 px.
    /// </summary>
    public sealed class TooltipDetector
    {
        // ============================================================
        // PODSTAWOWE USTAWIENIA
        // ============================================================

        private const int GridSize = 8;

        private const int MinCandidateWidth = 60;
        private const int MinCandidateHeight = 45;

        // Maksymalna szerokość FINALNEGO wycinka.
        private const int MAX_FINAL_WIDTH = 570;

        private const double StrongPixelBrightness = 150.0;
        private const double StrongPixelColorfulness = 18.0;
        private const double EdgeThreshold = 28.0;

        // ============================================================
        // WAGI DETEKCJI
        // ============================================================

        private const double CenterWeight = 0.20;
        private const double MouseWeight = 0.38;
        private const double TextWeight = 0.22;
        private const double DarknessWeight = 0.14;
        private const double EdgePenaltyWeight = 0.10;

        // ============================================================
        // FINALNY PADDING
        //
        // KAŻDĄ STRONĘ MOŻESZ ZMIENIAĆ OSOBNO
        // ============================================================

        private const int FINAL_PADDING_LEFT = 20;
        private const int FINAL_PADDING_RIGHT = 20;
        private const int FINAL_PADDING_TOP = 20;
        private const int FINAL_PADDING_BOTTOM = 20;

        // ============================================================
        // CZAS SZUKANIA
        //
        // UWAGA:
        // Detector analizuje pojedynczy screenshot.
        // Faktyczne przeszukiwanie przez 2 sekundy musi być
        // realizowane w Form1 poprzez kolejne screenshoty.
        // ============================================================

        private const int MIN_SCAN_TIME_MS = 2000;
        private const int DETECTION_INTERVAL_MS = 45;

        // ============================================================

        private sealed class Candidate
        {
            public Rectangle Bounds { get; init; }
            public double Score { get; init; }
        }

        // ============================================================
        // PUBLIC API
        // ============================================================

        public Task<Rectangle> FindTooltipBoundsAsync(
            Bitmap screenshot,
            Point mousePosition)
        {
            return FindTooltipBoundsAsync(
                screenshot,
                mousePosition,
                Point.Empty,
                null);
        }

        public Task<Rectangle> FindTooltipBoundsAsync(
            Bitmap screenshot,
            Point mousePosition,
            Point screenOrigin,
            Bitmap? previousScreenshot)
        {
            if (screenshot == null ||
                screenshot.Width < MinCandidateWidth ||
                screenshot.Height < MinCandidateHeight)
            {
                return Task.FromResult(Rectangle.Empty);
            }

            Rectangle result =
                DetectBestCandidate(
                    screenshot,
                    mousePosition,
                    screenOrigin,
                    previousScreenshot);

            return Task.FromResult(result);
        }

        /// <summary>
        /// Zachowuje cały wykryty prostokąt.
        /// </summary>
        public Task<Bitmap?> CropExactShapeAsync(
            Bitmap source,
            Rectangle detectedRect)
        {
            if (source == null)
                return Task.FromResult<Bitmap?>(null);

            Rectangle bounds =
                new Rectangle(
                    0,
                    0,
                    source.Width,
                    source.Height);

            detectedRect.Intersect(bounds);

            if (detectedRect.Width <= 0 ||
                detectedRect.Height <= 0)
            {
                return Task.FromResult<Bitmap?>(null);
            }

            return Task.FromResult<Bitmap?>(
                source.Clone(
                    detectedRect,
                    PixelFormat.Format32bppArgb));
        }

        // ============================================================
        // GŁÓWNA DETEKCJA
        // ============================================================

        private Rectangle DetectBestCandidate(
            Bitmap screenshot,
            Point mousePosition,
            Point screenOrigin,
            Bitmap? previousScreenshot)
        {
            using Bitmap normalized =
                To32BppArgb(screenshot);

            int width =
                normalized.Width;

            int height =
                normalized.Height;

            byte[] pixels =
                ReadPixels(normalized);

            byte[]? previousPixels = null;

            if (previousScreenshot != null &&
                previousScreenshot.Width == width &&
                previousScreenshot.Height == height)
            {
                using Bitmap previousNormalized =
                    To32BppArgb(previousScreenshot);

                previousPixels =
                    ReadPixels(previousNormalized);
            }

            int gridWidth =
                (width + GridSize - 1) /
                GridSize;

            int gridHeight =
                (height + GridSize - 1) /
                GridSize;

            int[,] ink =
                new int[
                    gridHeight,
                    gridWidth];

            int[,] diff =
                new int[
                    gridHeight,
                    gridWidth];

            BuildGridSignals(
                pixels,
                previousPixels,
                width,
                height,
                gridWidth,
                gridHeight,
                ink,
                diff);

            bool[,] active =
                BuildActiveGrid(
                    ink,
                    diff,
                    gridWidth,
                    gridHeight);

            // Pierwsze delikatne połączenie.
            active =
                Dilate(
                    active,
                    gridWidth,
                    gridHeight,
                    1);

            List<Candidate> candidates =
                ExtractCandidates(
                    active,
                    ink,
                    diff,
                    normalized,
                    pixels,
                    mousePosition,
                    screenOrigin,
                    gridWidth,
                    gridHeight);

            if (candidates.Count == 0)
                return Rectangle.Empty;

            Candidate best =
                candidates[0];

            for (int i = 1;
                 i < candidates.Count;
                 i++)
            {
                if (candidates[i].Score >
                    best.Score)
                {
                    best =
                        candidates[i];
                }
            }

            // Minimalny próg pewności.
            if (best.Score < 0.27)
                return Rectangle.Empty;

            // ========================================================
            // FINALNY PADDING
            // ========================================================

            Rectangle finalBounds =
                ExpandFinalBounds(
                    best.Bounds,
                    screenshot.Size);

            // ========================================================
            // TWARDY LIMIT 570 PX
            // ========================================================

            finalBounds =
                LimitWidth(
                    finalBounds,
                    MAX_FINAL_WIDTH,
                    screenshot.Size);

            return finalBounds;
        }

        // ============================================================
        // FINALNY PADDING
        // ============================================================

        private static Rectangle ExpandFinalBounds(
            Rectangle detectedRect,
            Size imageSize)
        {
            int left =
                Math.Max(
                    0,
                    detectedRect.Left -
                    FINAL_PADDING_LEFT);

            int top =
                Math.Max(
                    0,
                    detectedRect.Top -
                    FINAL_PADDING_TOP);

            int right =
                Math.Min(
                    imageSize.Width,
                    detectedRect.Right +
                    FINAL_PADDING_RIGHT);

            int bottom =
                Math.Min(
                    imageSize.Height,
                    detectedRect.Bottom +
                    FINAL_PADDING_BOTTOM);

            if (right <= left ||
                bottom <= top)
            {
                return detectedRect;
            }

            return Rectangle.FromLTRB(
                left,
                top,
                right,
                bottom);
        }

        // ============================================================
        // LIMIT SZEROKOŚCI
        // ============================================================

        private static Rectangle LimitWidth(
            Rectangle rect,
            int maxWidth,
            Size imageSize)
        {
            if (rect.Width <= maxWidth)
                return rect;

            // Zachowujemy środek wykrytego obszaru.
            int centerX =
                rect.Left +
                rect.Width / 2;

            int left =
                centerX -
                maxWidth / 2;

            int right =
                left +
                maxWidth;

            // Jeżeli wyszliśmy poza lewą krawędź.
            if (left < 0)
            {
                left = 0;
                right = maxWidth;
            }

            // Jeżeli wyszliśmy poza prawą krawędź.
            if (right > imageSize.Width)
            {
                right =
                    imageSize.Width;

                left =
                    Math.Max(
                        0,
                        right -
                        maxWidth);
            }

            return Rectangle.FromLTRB(
                left,
                rect.Top,
                right,
                rect.Bottom);
        }

        // ============================================================
        // BUDOWANIE SYGNAŁÓW SIATKI
        // ============================================================

        private static void BuildGridSignals(
            byte[] pixels,
            byte[]? previousPixels,
            int width,
            int height,
            int gridWidth,
            int gridHeight,
            int[,] ink,
            int[,] diff)
        {
            for (int y = 0;
                 y < height;
                 y++)
            {
                int rowOffset =
                    y * width * 4;

                for (int x = 0;
                     x < width;
                     x++)
                {
                    int i =
                        rowOffset +
                        x * 4;

                    byte b =
                        pixels[i];

                    byte g =
                        pixels[i + 1];

                    byte r =
                        pixels[i + 2];

                    double max =
                        Math.Max(
                            r,
                            Math.Max(
                                g,
                                b));

                    double min =
                        Math.Min(
                            r,
                            Math.Min(
                                g,
                                b));

                    double colorfulness =
                        max - min;

                    double brightness =
                        (r * 0.299) +
                        (g * 0.587) +
                        (b * 0.114);

                    bool foreground =
                        brightness >=
                            StrongPixelBrightness &&
                        (
                            colorfulness >=
                                StrongPixelColorfulness ||
                            brightness >= 205
                        );

                    if (foreground)
                    {
                        ink[
                            y / GridSize,
                            x / GridSize]++;
                    }

                    // =================================================
                    // PORÓWNANIE Z POPRZEDNIĄ KLATKĄ
                    // =================================================

                    if (previousPixels != null)
                    {
                        int pb =
                            previousPixels[i];

                        int pg =
                            previousPixels[i + 1];

                        int pr =
                            previousPixels[i + 2];

                        int d =
                            Math.Abs(
                                r - pr) +
                            Math.Abs(
                                g - pg) +
                            Math.Abs(
                                b - pb);

                        if (d >= 70)
                        {
                            diff[
                                y / GridSize,
                                x / GridSize]++;
                        }
                    }
                }
            }
        }

        // ============================================================
        // AKTYWNA SIATKA
        // ============================================================

        private static bool[,] BuildActiveGrid(
            int[,] ink,
            int[,] diff,
            int gridWidth,
            int gridHeight)
        {
            bool[,] active =
                new bool[
                    gridHeight,
                    gridWidth];

            for (int y = 0;
                 y < gridHeight;
                 y++)
            {
                for (int x = 0;
                     x < gridWidth;
                     x++)
                {
                    int cellInk =
                        ink[y, x];

                    int cellDiff =
                        diff[y, x];

                    bool textLike =
                        cellInk >= 3;

                    bool changedLike =
                        cellDiff >= 2;

                    active[y, x] =
                        textLike ||
                        changedLike;
                }
            }

            return active;
        }

        // ============================================================
        // DYLATACJA
        // ============================================================

        private static bool[,] Dilate(
            bool[,] source,
            int width,
            int height,
            int radius)
        {
            bool[,] result =
                new bool[
                    height,
                    width];

            for (int y = 0;
                 y < height;
                 y++)
            {
                for (int x = 0;
                     x < width;
                     x++)
                {
                    bool found =
                        false;

                    for (
                        int dy = -radius;
                        dy <= radius &&
                        !found;
                        dy++)
                    {
                        int yy =
                            y + dy;

                        if (yy < 0 ||
                            yy >= height)
                        {
                            continue;
                        }

                        for (
                            int dx = -radius;
                            dx <= radius;
                            dx++)
                        {
                            int xx =
                                x + dx;

                            if (xx < 0 ||
                                xx >= width)
                            {
                                continue;
                            }

                            if (source[
                                yy,
                                xx])
                            {
                                found =
                                    true;

                                break;
                            }
                        }
                    }

                    result[y, x] =
                        found;
                }
            }

            return result;
        }

        // ============================================================
        // WYODRĘBNIANIE KANDYDATÓW
        // ============================================================

        private static List<Candidate> ExtractCandidates(
            bool[,] active,
            int[,] ink,
            int[,] diff,
            Bitmap screenshot,
            byte[] pixels,
            Point mousePosition,
            Point screenOrigin,
            int gridWidth,
            int gridHeight)
        {
            bool[,] visited =
                new bool[
                    gridHeight,
                    gridWidth];

            var candidates =
                new List<Candidate>();

            for (int startY = 0;
                 startY < gridHeight;
                 startY++)
            {
                for (int startX = 0;
                     startX < gridWidth;
                     startX++)
                {
                    if (!active[
                            startY,
                            startX] ||
                        visited[
                            startY,
                            startX])
                    {
                        continue;
                    }

                    var queue =
                        new Queue<Point>();

                    queue.Enqueue(
                        new Point(
                            startX,
                            startY));

                    visited[
                        startY,
                        startX] =
                        true;

                    int minX =
                        startX;

                    int maxX =
                        startX;

                    int minY =
                        startY;

                    int maxY =
                        startY;

                    int totalInk =
                        0;

                    int totalDiff =
                        0;

                    int cellCount =
                        0;

                    while (queue.Count > 0)
                    {
                        Point p =
                            queue.Dequeue();

                        minX =
                            Math.Min(
                                minX,
                                p.X);

                        maxX =
                            Math.Max(
                                maxX,
                                p.X);

                        minY =
                            Math.Min(
                                minY,
                                p.Y);

                        maxY =
                            Math.Max(
                                maxY,
                                p.Y);

                        totalInk +=
                            ink[
                                p.Y,
                                p.X];

                        totalDiff +=
                            diff[
                                p.Y,
                                p.X];

                        cellCount++;

                        foreach (
                            Point n in
                            Neighbours4(
                                p.X,
                                p.Y,
                                gridWidth,
                                gridHeight))
                        {
                            if (!active[
                                    n.Y,
                                    n.X] ||
                                visited[
                                    n.Y,
                                    n.X])
                            {
                                continue;
                            }

                            visited[
                                n.Y,
                                n.X] =
                                true;

                            queue.Enqueue(n);
                        }
                    }

                    int left =
                        minX *
                        GridSize;

                    int top =
                        minY *
                        GridSize;

                    int right =
                        Math.Min(
                            screenshot.Width,
                            (maxX + 1) *
                            GridSize);

                    int bottom =
                        Math.Min(
                            screenshot.Height,
                            (maxY + 1) *
                            GridSize);

                    Rectangle rawBounds =
                        Rectangle.FromLTRB(
                            left,
                            top,
                            right,
                            bottom);

                    if (rawBounds.Width <
                        MinCandidateWidth ||
                        rawBounds.Height <
                        MinCandidateHeight)
                    {
                        continue;
                    }

                    // =================================================
                    // MAŁY PADDING TECHNICZNY
                    // =================================================

                    Rectangle padded =
                        PadAndClamp(
                            rawBounds,
                            14,
                            16,
                            screenshot.Size);

                    double score =
                        ScoreCandidate(
                            padded,
                            rawBounds,
                            totalInk,
                            totalDiff,
                            cellCount,
                            screenshot,
                            pixels,
                            mousePosition,
                            screenOrigin);

                    candidates.Add(
                        new Candidate
                        {
                            Bounds =
                                padded,

                            Score =
                                score
                        });
                }
            }

            candidates.Sort(
                (a, b) =>
                    b.Score.CompareTo(
                        a.Score));

            return candidates;
        }

        // ============================================================
        // OCENA KANDYDATA
        // ============================================================

        private static double ScoreCandidate(
            Rectangle bounds,
            Rectangle rawBounds,
            int totalInk,
            int totalDiff,
            int cellCount,
            Bitmap screenshot,
            byte[] pixels,
            Point mousePosition,
            Point screenOrigin)
        {
            double area =
                Math.Max(
                    1,
                    bounds.Width *
                    bounds.Height);

            // ========================================================
            // GĘSTOŚĆ TEKSTU
            // ========================================================

            double inkDensity =
                Math.Clamp(
                    totalInk /
                    (area / 8.0),
                    0.0,
                    1.0);

            // ========================================================
            // GĘSTOŚĆ ZMIAN
            // ========================================================

            double diffDensity =
                Math.Clamp(
                    totalDiff /
                    (area / 16.0),
                    0.0,
                    1.0);

            double textScore =
                Math.Clamp(
                    inkDensity * 3.0,
                    0.0,
                    1.0);

            textScore =
                (textScore * 0.72) +
                (diffDensity * 0.28);

            // ========================================================
            // ODLEGŁOŚĆ OD MYSZY
            // ========================================================

            Point center =
                new Point(
                    bounds.Left +
                        bounds.Width / 2,
                    bounds.Top +
                        bounds.Height / 2);

            double mouseDistance =
                Distance(
                    center,
                    mousePosition);

            double maxMouseDistance =
                Math.Sqrt(
                    (double)screenshot.Width *
                    screenshot.Width +
                    (double)screenshot.Height *
                    screenshot.Height);

            double mouseScore =
                1.0 -
                Math.Clamp(
                    mouseDistance /
                    (maxMouseDistance * 0.72),
                    0.0,
                    1.0);

            // ========================================================
            // ODLEGŁOŚĆ OD ŚRODKA EKRANU
            // ========================================================

            Rectangle primaryBounds =
                Screen.PrimaryScreen?.Bounds
                ??
                new Rectangle(
                    screenOrigin.X,
                    screenOrigin.Y,
                    screenshot.Width,
                    screenshot.Height);

            Point screenCenter =
                new Point(
                    primaryBounds.Width / 2 -
                        screenOrigin.X,
                    primaryBounds.Height / 2 -
                        screenOrigin.Y);

            screenCenter.X =
                Math.Clamp(
                    screenCenter.X,
                    0,
                    screenshot.Width);

            screenCenter.Y =
                Math.Clamp(
                    screenCenter.Y,
                    0,
                    screenshot.Height);

            double centerDistance =
                Distance(
                    center,
                    screenCenter);

            double centerMax =
                Math.Sqrt(
                    (double)screenshot.Width *
                    screenshot.Width +
                    (double)screenshot.Height *
                    screenshot.Height);

            double centerScore =
                1.0 -
                Math.Clamp(
                    centerDistance /
                    (centerMax * 0.72),
                    0.0,
                    1.0);

            // ========================================================
            // KARA ZA KRAWĘDŹ
            // ========================================================

            int edgeMargin =
                24;

            int nearestEdge =
                Math.Min(
                    Math.Min(
                        bounds.Left,
                        screenshot.Width -
                            bounds.Right),
                    Math.Min(
                        bounds.Top,
                        screenshot.Height -
                            bounds.Bottom));

            double edgePenalty =
                nearestEdge < edgeMargin
                ?
                1.0 -
                nearestEdge /
                (double)edgeMargin
                :
                0.0;

            // ========================================================
            // CIEMNE TŁO PANELU
            // ========================================================

            double darknessScore =
                ComputeDarkPanelScore(
                    screenshot,
                    pixels,
                    bounds);

            // ========================================================
            // KARA ZA OGROMNE KANDYDATY
            //
            // Nie odrzucamy ich całkowicie,
            // ale obniżamy ich wynik.
            // ========================================================

            double sizePenalty =
                0.0;

            if (bounds.Width >
                screenshot.Width * 0.90)
            {
                sizePenalty +=
                    0.08;
            }

            if (bounds.Height >
                screenshot.Height * 0.95)
            {
                sizePenalty +=
                    0.08;
            }

            // ========================================================
            // ZWARTOŚĆ
            // ========================================================

            double compactness =
                Math.Clamp(
                    (rawBounds.Width *
                     rawBounds.Height) /
                    Math.Max(
                        1.0,
                        screenshot.Width *
                        screenshot.Height *
                        0.20),
                    0.0,
                    1.0);

            // ========================================================
            // FINALNY SCORE
            // ========================================================

            double score =
                textScore *
                    TextWeight +

                mouseScore *
                    MouseWeight +

                centerScore *
                    CenterWeight +

                darknessScore *
                    DarknessWeight -

                edgePenalty *
                    EdgePenaltyWeight -

                sizePenalty +

                compactness *
                    0.05;

            return Math.Clamp(
                score,
                0.0,
                1.0);
        }

        // ============================================================
        // OCENA CIEMNEGO PANELU
        // ============================================================

        private static double ComputeDarkPanelScore(
            Bitmap screenshot,
            byte[] pixels,
            Rectangle bounds)
        {
            Rectangle inner =
                Rectangle.Inflate(
                    bounds,
                    -Math.Min(
                        10,
                        bounds.Width / 10),
                    -Math.Min(
                        10,
                        bounds.Height / 10));

            if (inner.Width <= 0 ||
                inner.Height <= 0)
            {
                return 0.0;
            }

            Rectangle outer =
                Rectangle.Inflate(
                    bounds,
                    10,
                    10);

            outer.Intersect(
                new Rectangle(
                    0,
                    0,
                    screenshot.Width,
                    screenshot.Height));

            double innerMean =
                MeanBrightness(
                    pixels,
                    screenshot.Width,
                    inner);

            double outerMean =
                MeanBrightness(
                    pixels,
                    screenshot.Width,
                    outer);

            double difference =
                outerMean -
                innerMean;

            return Math.Clamp(
                (difference + 5.0) /
                35.0,
                0.0,
                1.0);
        }

        // ============================================================
        // ŚREDNIA JASNOŚĆ
        // ============================================================

        private static double MeanBrightness(
            byte[] pixels,
            int width,
            Rectangle rect)
        {
            long sum =
                0;

            long count =
                0;

            for (int y = rect.Top;
                 y < rect.Bottom;
                 y += 2)
            {
                for (int x = rect.Left;
                     x < rect.Right;
                     x += 2)
                {
                    int i =
                        (y * width + x) *
                        4;

                    if (i < 0 ||
                        i + 2 >=
                        pixels.Length)
                    {
                        continue;
                    }

                    byte b =
                        pixels[i];

                    byte g =
                        pixels[i + 1];

                    byte r =
                        pixels[i + 2];

                    sum += (long)(
                        r * 0.299 +
                        g * 0.587 +
                        b * 0.114);

                    count++;
                }
            }

            return count == 0
                ? 0
                : sum /
                  (double)count;
        }

        // ============================================================
        // SĄSIEDZI
        // ============================================================

        private static IEnumerable<Point> Neighbours4(
            int x,
            int y,
            int width,
            int height)
        {
            if (x > 0)
            {
                yield return new Point(
                    x - 1,
                    y);
            }

            if (x + 1 < width)
            {
                yield return new Point(
                    x + 1,
                    y);
            }

            if (y > 0)
            {
                yield return new Point(
                    x,
                    y - 1);
            }

            if (y + 1 < height)
            {
                yield return new Point(
                    x,
                    y + 1);
            }
        }

        // ============================================================
        // PADDING TECHNICZNY
        // ============================================================

        private static Rectangle PadAndClamp(
            Rectangle rect,
            int horizontalPadding,
            int verticalPadding,
            Size imageSize)
        {
            int left =
                Math.Max(
                    0,
                    rect.Left -
                    horizontalPadding);

            int top =
                Math.Max(
                    0,
                    rect.Top -
                    verticalPadding);

            int right =
                Math.Min(
                    imageSize.Width,
                    rect.Right +
                    horizontalPadding);

            int bottom =
                Math.Min(
                    imageSize.Height,
                    rect.Bottom +
                    verticalPadding);

            return Rectangle.FromLTRB(
                left,
                top,
                right,
                bottom);
        }

        // ============================================================
        // ODLEGŁOŚĆ
        // ============================================================

        private static double Distance(
            Point a,
            Point b)
        {
            double dx =
                a.X - b.X;

            double dy =
                a.Y - b.Y;

            return Math.Sqrt(
                dx * dx +
                dy * dy);
        }

        // ============================================================
        // JASNOŚĆ PIKSELA
        // ============================================================

        private static double GetBrightness(
            byte[] pixels,
            int x,
            int y,
            int width)
        {
            int i =
                (y * width + x) *
                4;

            return
                (pixels[i + 2] * 0.299) +
                (pixels[i + 1] * 0.587) +
                (pixels[i] * 0.114);
        }

        // ============================================================
        // KONWERSJA BITMAPY
        // ============================================================

        private static Bitmap To32BppArgb(
            Bitmap source)
        {
            if (source.PixelFormat ==
                PixelFormat.Format32bppArgb)
            {
                return (Bitmap)source.Clone();
            }

            Bitmap converted =
                new Bitmap(
                    source.Width,
                    source.Height,
                    PixelFormat.Format32bppArgb);

            using (Graphics g =
                Graphics.FromImage(converted))
            {
                g.DrawImageUnscaled(
                    source,
                    0,
                    0);
            }

            return converted;
        }

        // ============================================================
        // ODCZYT PIXELI
        // ============================================================

        private static byte[] ReadPixels(
            Bitmap bitmap)
        {
            Rectangle rect =
                new Rectangle(
                    0,
                    0,
                    bitmap.Width,
                    bitmap.Height);

            BitmapData data =
                bitmap.LockBits(
                    rect,
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb);

            try
            {
                int stride =
                    Math.Abs(
                        data.Stride);

                int bytes =
                    stride *
                    bitmap.Height;

                byte[] buffer =
                    new byte[bytes];

                Marshal.Copy(
                    data.Scan0,
                    buffer,
                    0,
                    bytes);

                if (data.Stride ==
                    bitmap.Width * 4)
                {
                    return buffer;
                }

                byte[] compact =
                    new byte[
                        bitmap.Width *
                        bitmap.Height *
                        4];

                for (int y = 0;
                     y < bitmap.Height;
                     y++)
                {
                    Buffer.BlockCopy(
                        buffer,
                        y * stride,
                        compact,
                        y *
                        bitmap.Width *
                        4,
                        bitmap.Width *
                        4);
                }

                return compact;
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }
    }
}