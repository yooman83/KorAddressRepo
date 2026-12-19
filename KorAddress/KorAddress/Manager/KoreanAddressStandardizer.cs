using System.Text.RegularExpressions;
using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public sealed partial class KoreanAddressStandardizer : IKoreanAddressStandardizer
{
    private static readonly Dictionary<string, string> SidoAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["서울"] = "서울특별시",
        ["서울시"] = "서울특별시",
        ["서울특별시"] = "서울특별시",
        ["부산"] = "부산광역시",
        ["부산시"] = "부산광역시",
        ["부산광역시"] = "부산광역시",
        ["대구"] = "대구광역시",
        ["대구시"] = "대구광역시",
        ["대구광역시"] = "대구광역시",
        ["인천"] = "인천광역시",
        ["인천시"] = "인천광역시",
        ["인천광역시"] = "인천광역시",
        ["광주"] = "광주광역시",
        ["광주시"] = "광주광역시",
        ["광주광역시"] = "광주광역시",
        ["대전"] = "대전광역시",
        ["대전시"] = "대전광역시",
        ["대전광역시"] = "대전광역시",
        ["울산"] = "울산광역시",
        ["울산시"] = "울산광역시",
        ["울산광역시"] = "울산광역시",
        ["세종"] = "세종특별자치시",
        ["세종시"] = "세종특별자치시",
        ["세종특별자치시"] = "세종특별자치시",
        ["경기"] = "경기도",
        ["경기도"] = "경기도",
        ["강원"] = "강원특별자치도",
        ["강원도"] = "강원특별자치도",
        ["강원특별자치도"] = "강원특별자치도",
        ["충북"] = "충청북도",
        ["충청북도"] = "충청북도",
        ["충남"] = "충청남도",
        ["충청남도"] = "충청남도",
        ["전북"] = "전북특별자치도",
        ["전라북도"] = "전북특별자치도",
        ["전북특별자치도"] = "전북특별자치도",
        ["전남"] = "전라남도",
        ["전라남도"] = "전라남도",
        ["전남광주통합특별시"] = "전남광주통합특별시",
        ["경북"] = "경상북도",
        ["경상북도"] = "경상북도",
        ["경남"] = "경상남도",
        ["경상남도"] = "경상남도",
        ["제주"] = "제주특별자치도",
        ["제주도"] = "제주특별자치도",
        ["제주특별자치도"] = "제주특별자치도"
    };

    public ParsedAddress Parse(string rawAddress)
    {
        var working = (rawAddress ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(working))
        {
            return new ParsedAddress(
                RawInput: rawAddress ?? string.Empty,
                Sido: null,
                Sigungu: null,
                RoadName: null,
                IsUnderground: false,
                BuildingMainNo: null,
                BuildingSubNo: null,
                DetailAddress: null,
                ReferenceNote: null,
                FullAddress: string.Empty);
        }

        // 1. Capture trailing parenthetical reference note: e.g. "(역삼동, 강남파이낸스센터)"
        string? referenceNote = null;
        var parenMatch = TrailingParensRegex().Match(working);
        if (parenMatch.Success)
        {
            referenceNote = parenMatch.Groups["note"].Value.Trim();
            working = working[..parenMatch.Index].Trim().TrimEnd(',').Trim();
        }

        // 2. Match 시/도 at start
        string? sido = null;
        var tokens = working.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int idx = 0;

        if (idx < tokens.Length && SidoAliases.TryGetValue(tokens[idx], out var canonicalSido))
        {
            sido = canonicalSido;
            idx++;
        }

        // 3. Match 시/군/구 (handles both "강남구" and "수원시 영통구" / "성남시 분당구")
        string? sigungu = null;
        if (idx < tokens.Length && IsSigunguToken(tokens[idx]))
        {
            sigungu = tokens[idx];
            idx++;

            if (idx < tokens.Length && tokens[idx].EndsWith("구", StringComparison.Ordinal))
            {
                sigungu = $"{sigungu} {tokens[idx]}";
                idx++;
            }
        }

        var remainder = string.Join(' ', tokens[idx..]);

        // 4. Extract 도로명 + (지하) + 건물본번(-건물부번) + 상세주소
        string? roadName = null;
        bool isUnderground = false;
        int? mainNo = null;
        int? subNo = null;
        string? detailAddress = null;

        var roadMatch = RoadAndBuildingRegex().Match(remainder);
        if (roadMatch.Success)
        {
            roadName = roadMatch.Groups["road"].Value.Trim();
            isUnderground = roadMatch.Groups["underground"].Success;

            if (int.TryParse(roadMatch.Groups["main"].Value, out var m))
                mainNo = m;

            if (roadMatch.Groups["sub"].Success && int.TryParse(roadMatch.Groups["sub"].Value, out var s))
                subNo = s;

            var afterBuilding = remainder[(roadMatch.Index + roadMatch.Length)..].Trim();
            var detailMatch = DetailAddressRegex().Match(afterBuilding);
            if (detailMatch.Success)
            {
                detailAddress = detailMatch.Value.Trim().TrimStart(',').Trim();
            }
            else if (!string.IsNullOrWhiteSpace(afterBuilding))
            {
                detailAddress = afterBuilding.TrimStart(',').Trim();
            }
        }

        var buildingNumber = mainNo is null
            ? null
            : $"{(isUnderground ? "지하" : string.Empty)}{mainNo}{(subNo is null ? string.Empty : $"-{subNo}")}";
        var fullAddress = string.Join(' ', new[]
        {
            sido,
            sigungu,
            roadName,
            buildingNumber,
            detailAddress,
            referenceNote is null ? null : $"({referenceNote})"
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        return new ParsedAddress(
            RawInput: rawAddress ?? string.Empty,
            Sido: sido,
            Sigungu: sigungu,
            RoadName: roadName,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo,
            DetailAddress: detailAddress,
            ReferenceNote: referenceNote,
            FullAddress: fullAddress
        );
    }

    private static bool IsSigunguToken(string token) =>
        token.EndsWith("시", StringComparison.Ordinal) ||
        token.EndsWith("군", StringComparison.Ordinal) ||
        token.EndsWith("구", StringComparison.Ordinal);

    [GeneratedRegex(@"\s*\((?<note>[^()]+)\)\s*$", RegexOptions.Compiled)]
    private static partial Regex TrailingParensRegex();

    // Matches Korean road names ending in 대로/로/길 (including numbered 길 like 62길 or 288번길),
    // optional '지하', main building number, and optional '-sub' number.
    [GeneratedRegex(
        @"(?<road>[가-힣A-Za-z0-9·\-]+?(?:대로|로|길)(?:\s*\d+번?길)?)\s+(?<underground>지하\s*)?(?<main>\d+)(?:\s*-\s*(?<sub>\d+))?",
        RegexOptions.Compiled)]
    private static partial Regex RoadAndBuildingRegex();

    // Extracts 동/층/호 or comma-separated detail segments after the building number.
    [GeneratedRegex(
        @"^(?:,\s*)?(?<detail>(?:\d+\s*동|\d+\s*층|\d+\s*호|B?\d+\s*층|지하\s*\d+\s*층|제?\d+동\s*제?\d+호).*)$",
        RegexOptions.Compiled)]
    private static partial Regex DetailAddressRegex();
}