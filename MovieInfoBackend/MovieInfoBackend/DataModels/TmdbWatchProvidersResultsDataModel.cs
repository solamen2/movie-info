using System.Text.Json.Serialization;

namespace MovieInfoBackend.DataModels;

// The TMDB keys its watch providers by country code. The app purposely reads only the US entry (see MovieViewModel,
// TvSeriesViewModel and TvSeasonViewModel), so the other countries here are not kept up to date with the TMDB's list:
// any country the TMDB sends that is not listed is simply ignored when deserializing.
public record TmdbWatchProvidersResultsDataModel
{
    [JsonPropertyName("AD")]
    public TmdbWatchProviderCountryDataModel? AD { get; init; }
    [JsonPropertyName("AE")]
    public TmdbWatchProviderCountryDataModel? AE { get; init; }
    [JsonPropertyName("AG")]
    public TmdbWatchProviderCountryDataModel? AG { get; init; }
    [JsonPropertyName("AL")]
    public TmdbWatchProviderCountryDataModel? AL { get; init; }
    [JsonPropertyName("AR")]
    public TmdbWatchProviderCountryDataModel? AR { get; init; }
    [JsonPropertyName("AT")]
    public TmdbWatchProviderCountryDataModel? AT { get; init; }
    [JsonPropertyName("AU")]
    public TmdbWatchProviderCountryDataModel? AU { get; init; }
    [JsonPropertyName("BA")]
    public TmdbWatchProviderCountryDataModel? BA { get; init; }
    [JsonPropertyName("BB")]
    public TmdbWatchProviderCountryDataModel? BB { get; init; }
    [JsonPropertyName("BE")]
    public TmdbWatchProviderCountryDataModel? BE { get; init; }
    [JsonPropertyName("BG")]
    public TmdbWatchProviderCountryDataModel? BG { get; init; }
    [JsonPropertyName("BH")]
    public TmdbWatchProviderCountryDataModel? BH { get; init; }
    [JsonPropertyName("BO")]
    public TmdbWatchProviderCountryDataModel? BO { get; init; }
    [JsonPropertyName("BR")]
    public TmdbWatchProviderCountryDataModel? BR { get; init; }
    [JsonPropertyName("BS")]
    public TmdbWatchProviderCountryDataModel? BS { get; init; }
    [JsonPropertyName("BZ")]
    public TmdbWatchProviderCountryDataModel? BZ { get; init; }
    [JsonPropertyName("CA")]
    public TmdbWatchProviderCountryDataModel? CA { get; init; }
    [JsonPropertyName("CH")]
    public TmdbWatchProviderCountryDataModel? CH { get; init; }
    [JsonPropertyName("CI")]
    public TmdbWatchProviderCountryDataModel? CI { get; init; }
    [JsonPropertyName("CL")]
    public TmdbWatchProviderCountryDataModel? CL { get; init; }
    [JsonPropertyName("CM")]
    public TmdbWatchProviderCountryDataModel? CM { get; init; }
    [JsonPropertyName("CO")]
    public TmdbWatchProviderCountryDataModel? CO { get; init; }
    [JsonPropertyName("CR")]
    public TmdbWatchProviderCountryDataModel? CR { get; init; }
    [JsonPropertyName("CV")]
    public TmdbWatchProviderCountryDataModel? CV { get; init; }
    [JsonPropertyName("CZ")]
    public TmdbWatchProviderCountryDataModel? CZ { get; init; }
    [JsonPropertyName("DE")]
    public TmdbWatchProviderCountryDataModel? DE { get; init; }
    [JsonPropertyName("DK")]
    public TmdbWatchProviderCountryDataModel? DK { get; init; }
    [JsonPropertyName("DO")]
    public TmdbWatchProviderCountryDataModel? DO { get; init; }
    [JsonPropertyName("DZ")]
    public TmdbWatchProviderCountryDataModel? DZ { get; init; }
    [JsonPropertyName("EC")]
    public TmdbWatchProviderCountryDataModel? EC { get; init; }
    [JsonPropertyName("EE")]
    public TmdbWatchProviderCountryDataModel? EE { get; init; }
    [JsonPropertyName("EG")]
    public TmdbWatchProviderCountryDataModel? EG { get; init; }
    [JsonPropertyName("ES")]
    public TmdbWatchProviderCountryDataModel? ES { get; init; }
    [JsonPropertyName("FI")]
    public TmdbWatchProviderCountryDataModel? FI { get; init; }
    [JsonPropertyName("FJ")]
    public TmdbWatchProviderCountryDataModel? FJ { get; init; }
    [JsonPropertyName("FR")]
    public TmdbWatchProviderCountryDataModel? FR { get; init; }
    [JsonPropertyName("GB")]
    public TmdbWatchProviderCountryDataModel? GB { get; init; }
    [JsonPropertyName("GF")]
    public TmdbWatchProviderCountryDataModel? GF { get; init; }
    [JsonPropertyName("GG")]
    public TmdbWatchProviderCountryDataModel? GG { get; init; }
    [JsonPropertyName("GH")]
    public TmdbWatchProviderCountryDataModel? GH { get; init; }
    [JsonPropertyName("GI")]
    public TmdbWatchProviderCountryDataModel? GI { get; init; }
    [JsonPropertyName("GQ")]
    public TmdbWatchProviderCountryDataModel? GQ { get; init; }
    [JsonPropertyName("GR")]
    public TmdbWatchProviderCountryDataModel? GR { get; init; }
    [JsonPropertyName("GT")]
    public TmdbWatchProviderCountryDataModel? GT { get; init; }
    [JsonPropertyName("GY")]
    public TmdbWatchProviderCountryDataModel? GY { get; init; }
    [JsonPropertyName("HK")]
    public TmdbWatchProviderCountryDataModel? HK { get; init; }
    [JsonPropertyName("HN")]
    public TmdbWatchProviderCountryDataModel? HN { get; init; }
    [JsonPropertyName("HR")]
    public TmdbWatchProviderCountryDataModel? HR { get; init; }
    [JsonPropertyName("HU")]
    public TmdbWatchProviderCountryDataModel? HU { get; init; }
    [JsonPropertyName("ID")]
    public TmdbWatchProviderCountryDataModel? ID { get; init; }
    [JsonPropertyName("IE")]
    public TmdbWatchProviderCountryDataModel? IE { get; init; }
    [JsonPropertyName("IL")]
    public TmdbWatchProviderCountryDataModel? IL { get; init; }
    [JsonPropertyName("IN")]
    public TmdbWatchProviderCountryDataModel? IN { get; init; }
    [JsonPropertyName("IQ")]
    public TmdbWatchProviderCountryDataModel? IQ { get; init; }
    [JsonPropertyName("IS")]
    public TmdbWatchProviderCountryDataModel? IS { get; init; }
    [JsonPropertyName("IT")]
    public TmdbWatchProviderCountryDataModel? IT { get; init; }
    [JsonPropertyName("JM")]
    public TmdbWatchProviderCountryDataModel? JM { get; init; }
    [JsonPropertyName("JO")]
    public TmdbWatchProviderCountryDataModel? JO { get; init; }
    [JsonPropertyName("JP")]
    public TmdbWatchProviderCountryDataModel? JP { get; init; }
    [JsonPropertyName("KE")]
    public TmdbWatchProviderCountryDataModel? KE { get; init; }
    [JsonPropertyName("KR")]
    public TmdbWatchProviderCountryDataModel? KR { get; init; }
    [JsonPropertyName("KW")]
    public TmdbWatchProviderCountryDataModel? KW { get; init; }
    [JsonPropertyName("LB")]
    public TmdbWatchProviderCountryDataModel? LB { get; init; }
    [JsonPropertyName("LC")]
    public TmdbWatchProviderCountryDataModel? LC { get; init; }
    [JsonPropertyName("LI")]
    public TmdbWatchProviderCountryDataModel? LI { get; init; }
    [JsonPropertyName("LT")]
    public TmdbWatchProviderCountryDataModel? LT { get; init; }
    [JsonPropertyName("LV")]
    public TmdbWatchProviderCountryDataModel? LV { get; init; }
    [JsonPropertyName("LY")]
    public TmdbWatchProviderCountryDataModel? LY { get; init; }
    [JsonPropertyName("MC")]
    public TmdbWatchProviderCountryDataModel? MC { get; init; }
    [JsonPropertyName("MD")]
    public TmdbWatchProviderCountryDataModel? MD { get; init; }
    [JsonPropertyName("ME")]
    public TmdbWatchProviderCountryDataModel? ME { get; init; }
    [JsonPropertyName("MG")]
    public TmdbWatchProviderCountryDataModel? MG { get; init; }
    [JsonPropertyName("MK")]
    public TmdbWatchProviderCountryDataModel? MK { get; init; }
    [JsonPropertyName("ML")]
    public TmdbWatchProviderCountryDataModel? ML { get; init; }
    [JsonPropertyName("MT")]
    public TmdbWatchProviderCountryDataModel? MT { get; init; }
    [JsonPropertyName("MU")]
    public TmdbWatchProviderCountryDataModel? MU { get; init; }
    [JsonPropertyName("MX")]
    public TmdbWatchProviderCountryDataModel? MX { get; init; }
    [JsonPropertyName("MY")]
    public TmdbWatchProviderCountryDataModel? MY { get; init; }
    [JsonPropertyName("MZ")]
    public TmdbWatchProviderCountryDataModel? MZ { get; init; }
    [JsonPropertyName("NE")]
    public TmdbWatchProviderCountryDataModel? NE { get; init; }
    [JsonPropertyName("NG")]
    public TmdbWatchProviderCountryDataModel? NG { get; init; }
    [JsonPropertyName("NI")]
    public TmdbWatchProviderCountryDataModel? NI { get; init; }
    [JsonPropertyName("NL")]
    public TmdbWatchProviderCountryDataModel? NL { get; init; }
    [JsonPropertyName("NO")]
    public TmdbWatchProviderCountryDataModel? NO { get; init; }
    [JsonPropertyName("NZ")]
    public TmdbWatchProviderCountryDataModel? NZ { get; init; }
    [JsonPropertyName("OM")]
    public TmdbWatchProviderCountryDataModel? OM { get; init; }
    [JsonPropertyName("PA")]
    public TmdbWatchProviderCountryDataModel? PA { get; init; }
    [JsonPropertyName("PE")]
    public TmdbWatchProviderCountryDataModel? PE { get; init; }
    [JsonPropertyName("PH")]
    public TmdbWatchProviderCountryDataModel? PH { get; init; }
    [JsonPropertyName("PK")]
    public TmdbWatchProviderCountryDataModel? PK { get; init; }
    [JsonPropertyName("PL")]
    public TmdbWatchProviderCountryDataModel? PL { get; init; }
    [JsonPropertyName("PS")]
    public TmdbWatchProviderCountryDataModel? PS { get; init; }
    [JsonPropertyName("PT")]
    public TmdbWatchProviderCountryDataModel? PT { get; init; }
    [JsonPropertyName("PY")]
    public TmdbWatchProviderCountryDataModel? PY { get; init; }
    [JsonPropertyName("QA")]
    public TmdbWatchProviderCountryDataModel? QA { get; init; }
    [JsonPropertyName("RO")]
    public TmdbWatchProviderCountryDataModel? RO { get; init; }
    [JsonPropertyName("RS")]
    public TmdbWatchProviderCountryDataModel? RS { get; init; }
    [JsonPropertyName("RU")]
    public TmdbWatchProviderCountryDataModel? RU { get; init; }
    [JsonPropertyName("SA")]
    public TmdbWatchProviderCountryDataModel? SA { get; init; }
    [JsonPropertyName("SC")]
    public TmdbWatchProviderCountryDataModel? SC { get; init; }
    [JsonPropertyName("SE")]
    public TmdbWatchProviderCountryDataModel? SE { get; init; }
    [JsonPropertyName("SG")]
    public TmdbWatchProviderCountryDataModel? SG { get; init; }
    [JsonPropertyName("SI")]
    public TmdbWatchProviderCountryDataModel? SI { get; init; }
    [JsonPropertyName("SK")]
    public TmdbWatchProviderCountryDataModel? SK { get; init; }
    [JsonPropertyName("SM")]
    public TmdbWatchProviderCountryDataModel? SM { get; init; }
    [JsonPropertyName("SN")]
    public TmdbWatchProviderCountryDataModel? SN { get; init; }
    [JsonPropertyName("SV")]
    public TmdbWatchProviderCountryDataModel? SV { get; init; }
    [JsonPropertyName("TC")]
    public TmdbWatchProviderCountryDataModel? TC { get; init; }
    [JsonPropertyName("TD")]
    public TmdbWatchProviderCountryDataModel? TD { get; init; }
    [JsonPropertyName("TH")]
    public TmdbWatchProviderCountryDataModel? TH { get; init; }
    [JsonPropertyName("TR")]
    public TmdbWatchProviderCountryDataModel? TR { get; init; }
    [JsonPropertyName("TT")]
    public TmdbWatchProviderCountryDataModel? TT { get; init; }
    [JsonPropertyName("TW")]
    public TmdbWatchProviderCountryDataModel? TW { get; init; }
    [JsonPropertyName("TZ")]
    public TmdbWatchProviderCountryDataModel? TZ { get; init; }
    [JsonPropertyName("UG")]
    public TmdbWatchProviderCountryDataModel? UG { get; init; }
    [JsonPropertyName("US")]
    public TmdbWatchProviderCountryDataModel? US { get; init; }
    [JsonPropertyName("UY")]
    public TmdbWatchProviderCountryDataModel? UY { get; init; }
    [JsonPropertyName("VE")]
    public TmdbWatchProviderCountryDataModel? VE { get; init; }
    [JsonPropertyName("YE")]
    public TmdbWatchProviderCountryDataModel? YE { get; init; }
    [JsonPropertyName("ZA")]
    public TmdbWatchProviderCountryDataModel? ZA { get; init; }
    [JsonPropertyName("ZM")]
    public TmdbWatchProviderCountryDataModel? ZM { get; init; }
    [JsonPropertyName("ZW")]
    public TmdbWatchProviderCountryDataModel? ZW { get; init; }
    
    public override string ToString()
    {
        return $"US:\n*****\n{US}";
    }

}
