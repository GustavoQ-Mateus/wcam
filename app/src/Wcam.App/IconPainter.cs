namespace Wcam.App;

internal static class IconPainter
{
    public const uint Data = 0xFF3ECF8E;
    public const uint Ink = 0xFFFFFFFF;
    public const uint Faint = 0xFF949494;
    public const uint Raised = 0xFF2A2A2A;
    private const uint Clear = 0x00000000;
    private const int Supersample = 4;
    private const double Extent = 23;
    private const double MarkSize = 18 / Extent;
    private const double MarkRadius = 4.5 / Extent;
    private const double RingCenter = 9 / Extent;
    private const double RingRadius = 4.125 / Extent;
    private const double RingHalfWidth = 0.75 / Extent;
    private const double BadgeCenter = 19 / Extent;
    private const double BadgeRadius = 4 / Extent;
    private const double BadgeGap = 1 / Extent;
    private const double PausedCorner = 0.5;
    private const double DashedInner = 0.5;
    private const int Dashes = 8;

    public static uint[] Paint(TrayBadge badge, int size)
    {
        var pixels = new uint[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = Pixel(badge, x, y, size);
            }
        }
        return pixels;
    }

    private static uint Pixel(TrayBadge badge, int x, int y, int size)
    {
        double alpha = 0, red = 0, green = 0, blue = 0;
        const int samples = Supersample * Supersample;
        for (int sampleY = 0; sampleY < Supersample; sampleY++)
        {
            for (int sampleX = 0; sampleX < Supersample; sampleX++)
            {
                double u = (x + (sampleX + 0.5) / Supersample) / size;
                double v = (y + (sampleY + 0.5) / Supersample) / size;
                uint color = Sample(badge, u, v);
                double weight = (color >> 24) / 255.0;
                alpha += weight;
                red += ((color >> 16) & 0xFF) * weight;
                green += ((color >> 8) & 0xFF) * weight;
                blue += (color & 0xFF) * weight;
            }
        }
        if (alpha == 0)
        {
            return Clear;
        }
        return (uint)Math.Round(alpha / samples * 255) << 24
            | (uint)Math.Round(red / alpha) << 16
            | (uint)Math.Round(green / alpha) << 8
            | (uint)Math.Round(blue / alpha);
    }

    private static uint Sample(TrayBadge badge, double u, double v)
    {
        double badgeU = (u - BadgeCenter) / BadgeRadius;
        double badgeV = (v - BadgeCenter) / BadgeRadius;
        double badgeDistance = Math.Sqrt(badgeU * badgeU + badgeV * badgeV);
        if (InBadge(badge, badgeU, badgeV, badgeDistance))
        {
            return BadgeColor(badge);
        }
        if (badgeDistance <= 1 + BadgeGap / BadgeRadius || Math.Max(Math.Abs(badgeU), Math.Abs(badgeV)) <= 1)
        {
            return Clear;
        }
        if (!InRoundedSquare(u, v, MarkSize, MarkRadius))
        {
            return Clear;
        }
        double ring = Math.Sqrt((u - RingCenter) * (u - RingCenter) + (v - RingCenter) * (v - RingCenter));
        return Math.Abs(ring - RingRadius) <= RingHalfWidth ? Ink : Raised;
    }

    private static bool InBadge(TrayBadge badge, double u, double v, double distance) => badge switch
    {
        TrayBadge.Paused => InRoundedSquare((u + 1) / 2, (v + 1) / 2, 1, PausedCorner / 2),
        TrayBadge.Waiting => distance <= 1 && distance >= DashedInner && InDash(u, v),
        _ => distance <= 1,
    };

    private static bool InDash(double u, double v)
    {
        double turn = (Math.Atan2(v, u) / (2 * Math.PI) + 1) % 1;
        return (int)(turn * Dashes * 2) % 2 == 0;
    }

    private static uint BadgeColor(TrayBadge badge) => badge switch
    {
        TrayBadge.Live => Data,
        TrayBadge.Paused => Ink,
        _ => Faint,
    };

    private static bool InRoundedSquare(double u, double v, double side, double radius)
    {
        if (u < 0 || v < 0 || u > side || v > side)
        {
            return false;
        }
        double cornerU = Math.Max(Math.Abs(u - side / 2) - (side / 2 - radius), 0);
        double cornerV = Math.Max(Math.Abs(v - side / 2) - (side / 2 - radius), 0);
        return cornerU * cornerU + cornerV * cornerV <= radius * radius;
    }
}
