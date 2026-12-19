using System.Text.RegularExpressions;
using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public sealed partial class EnglishAddressStandardizer : IEnglishAddressStandardizer
{
    private static readonly Dictionary<string, string> SidoAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Seoul"] = "Seoul",
        ["Seoul-si"] = "Seoul",
        ["Busan"] = "Busan",
        ["Busan-si"] = "Busan",
        ["Daegu"] = "Daegu",
        ["Daegu-si"] = "Daegu",
        ["Incheon"] = "Incheon",
        ["Incheon-si"] = "Incheon",
        ["Gwangju"] = "Gwangju",
        ["Gwangju-si"] = "Gwangju",
        ["Daejeon"] = "Daejeon",
        ["Daejeon-si"] = "Daejeon",
        ["Ulsan"] = "Ulsan",
        ["Ulsan-si"] = "Ulsan",
        ["Sejong"] = "Sejong-si",
        ["Sejong-si"] = "Sejong-si",
        ["Gyeonggi"] = "Gyeonggi-do",
        ["Gyeonggi-do"] = "Gyeonggi-do",
        ["Gangwon"] = "Gangwon-do",
        ["Gangwon-do"] = "Gangwon-do",
        ["Chungbuk"] = "Chungcheongbuk-do",
        ["Chungcheongbuk-do"] = "Chungcheongbuk-do",
        ["Chungnam"] = "Chungcheongnam-do",
        ["Chungcheongnam-do"] = "Chungcheongnam-do",
        ["Jeonbuk"] = "Jeonbuk-do",
        ["Jeollabuk-do"] = "Jeonbuk-do",
        ["Jeonbuk-do"] = "Jeonbuk-do",
        ["Jeonnam"] = "Jeollanam-do",
        ["Jeollanam-do"] = "Jeollanam-do",
        ["Gyeongbuk"] = "Gyeongsangbuk-do",
        ["Gyeongsangbuk-do"] = "Gyeongsangbuk-do",
        ["Gyeongnam"] = "Gyeongsangnam-do",
        ["Gyeongsangnam-do"] = "Gyeongsangnam-do",
        ["Jeju"] = "Jeju-do",
        ["Jeju-do"] = "Jeju-do"
    };

    public ParsedAddress Parse(string rawAddress)
    {
        var working = (rawAddress ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(working))
        {
            return new ParsedAddress(
                rawAddress ?? string.Empty,
                null,
                null,
                null,
                false,
                null,
                null,
                null,
                null,
                IsEnglish: true,
                FullAddress: string.Empty);
        }

        working = TrailingCountryRegex().Replace(working, string.Empty).Trim().TrimEnd(',').Trim();

        string? embeddedPostal = null;
        var postalMatch = TrailingPostalRegex().Match(working);
        if (postalMatch.Success)
        {
            embeddedPostal = postalMatch.Groups["postal"].Value;
            working = working[..postalMatch.Index].Trim().TrimEnd(',').Trim();
        }

        var segments = working
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        string? roadNameEng = null;
        bool isUnderground = false;
        int? mainNo = null;
        int? subNo = null;
        int streetSegmentIndex = -1;

        for (int i = 0; i < segments.Count; i++)
        {
            var m = EnglishRoadAndBuildingRegex().Match(segments[i]);
            if (m.Success)
            {
                streetSegmentIndex = i;
                isUnderground = m.Groups["underground"].Success;
                mainNo = int.Parse(m.Groups["main"].Value);
                if (m.Groups["sub"].Success && int.TryParse(m.Groups["sub"].Value, out var s))
                {
                    subNo = s;
                }
                roadNameEng = m.Groups["road"].Value.Trim();
                break;
            }
        }

        string? detailAddress = null;
        string? sigunguEng = null;
        string? sidoEng = null;

        if (streetSegmentIndex > 0)
        {
            detailAddress = string.Join(", ", segments.Take(streetSegmentIndex));
        }

        if (streetSegmentIndex >= 0)
        {
            var afterStreet = segments.Skip(streetSegmentIndex + 1).ToList();
            if (afterStreet.Count == 1)
            {
                if (SidoAliases.TryGetValue(afterStreet[0], out var canonicalSido))
                {
                    sidoEng = canonicalSido;
                }
                else if (afterStreet[0].EndsWith("-gu", StringComparison.OrdinalIgnoreCase) ||
                         afterStreet[0].EndsWith("-gun", StringComparison.OrdinalIgnoreCase) ||
                         afterStreet[0].EndsWith("-si", StringComparison.OrdinalIgnoreCase))
                {
                    sigunguEng = afterStreet[0];
                }
                else
                {
                    sidoEng = afterStreet[0];
                }
            }
            else if (afterStreet.Count >= 2)
            {
                sigunguEng = afterStreet[0];
                sidoEng = SidoAliases.TryGetValue(afterStreet[^1], out var canonicalSido)
                    ? canonicalSido
                    : afterStreet[^1];
            }
        }

        var buildingNumber = mainNo is null
            ? null
            : $"{(isUnderground ? "B" : string.Empty)}{mainNo}{(subNo is null ? string.Empty : $"-{subNo}")}";
        var streetAddress = string.Join(' ', new[] { buildingNumber, roadNameEng }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        var fullAddress = string.Join(", ", new[]
        {
            detailAddress,
            streetAddress,
            sigunguEng,
            sidoEng,
            embeddedPostal
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        return new ParsedAddress(
            RawInput: rawAddress ?? string.Empty,
            Sido: sidoEng,
            Sigungu: sigunguEng,
            RoadName: roadNameEng,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo,
            DetailAddress: detailAddress,
            ReferenceNote: null,
            IsEnglish: true,
            PostalCode: embeddedPostal,
            FullAddress: fullAddress);
    }

    [GeneratedRegex(@"(?:,\s*|\s+)(?:Republic of Korea|South Korea|Korea)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex TrailingCountryRegex();

    [GeneratedRegex(@"(?:,\s*|\s+)(?<postal>\d{5})\s*$", RegexOptions.Compiled)]
    private static partial Regex TrailingPostalRegex();

    [GeneratedRegex(
        @"^(?<underground>B)?(?<main>\d+)(?:-(?<sub>\d+))?\s+(?<road>[A-Za-z0-9\-\.\s]+?(?:daero|ro|gil)(?:\s+\d+(?:-?(?:beon)?gil))?)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnglishRoadAndBuildingRegex();
}
