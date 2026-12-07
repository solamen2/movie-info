using MovieInfoBackend.DataModels;
using MovieInfoBackend.ViewModels;
using Xunit.Abstractions;

namespace TestMovieInfoBackend.DataModels;

public class TvSeasonViewModelTests
{
    private string tmdbHttpClientTvSeasonResponse;
    private string tmdbHttpClientTvSeasonWatchProvidersResponse;

    public TvSeasonViewModelTests(ITestOutputHelper output)
    {   
        // Arrange

        string testTvSeasonDataFilename = "TmdbHttpClientTvSeasonResponse.json";
        string testTvSeasonWatchProvidersDataFilename = "TmdbHttpClientTvSeasonWatchProvidersResponse.json";

        using (StreamReader sr = File.OpenText($"../../../TestData/{testTvSeasonDataFilename}"))
        {
            tmdbHttpClientTvSeasonResponse = sr.ReadToEnd();
        }
        if (String.IsNullOrWhiteSpace(tmdbHttpClientTvSeasonResponse))
        {
            throw new ArgumentException($"{testTvSeasonDataFilename} is not valid test data.");
        }

        using (StreamReader sr = File.OpenText($"../../../TestData/{testTvSeasonWatchProvidersDataFilename}"))
        {
            tmdbHttpClientTvSeasonWatchProvidersResponse = sr.ReadToEnd();
        }
        if (String.IsNullOrWhiteSpace(tmdbHttpClientTvSeasonWatchProvidersResponse))
        {
            throw new ArgumentException($"{testTvSeasonWatchProvidersDataFilename} is not valid test data.");
        }
    }

    [Fact]
    public void GetViewModelFromDataModel_ValidDataModel_ReturnsValidViewModel()
    {
        // Arrange (continued)

        TmdbTvSeasonResponseDataModel? tmdbTvSeasonResponse = TmdbHttpClient.GetTvSeasonModelFromResponse(tmdbHttpClientTvSeasonResponse);
        Assert.NotNull(tmdbTvSeasonResponse);

        TmdbWatchProvidersResponseDataModel? tmdbTvSeasonWatchProvidersResponse = TmdbHttpClient.GetWatchProvidersModelFromResponse(tmdbHttpClientTvSeasonWatchProvidersResponse);
        Assert.NotNull(tmdbTvSeasonWatchProvidersResponse);

        // Act

        TvSeasonViewModel tvSeasonViewModel = new(tmdbTvSeasonResponse, 
                                                  tmdbTvSeasonWatchProvidersResponse);
        
        // Assert
        
        Assert.NotNull(tvSeasonViewModel);

        // NOTE: Only checking fields which are transformed by the view model. Other fields have been covered by data model tests or ToString() test below
        Assert.NotNull(tvSeasonViewModel.FirstAirDate);
        DateOnly FirstAirDateNotNull = (DateOnly)tvSeasonViewModel.FirstAirDate;
        Assert.Equal("10/02/2001", FirstAirDateNotNull.ToString("MM/dd/yyy"));
        Assert.NotNull(tvSeasonViewModel.Episodes);
        List<TvSeasonEpisodeViewModel> episodes = tvSeasonViewModel.Episodes;
        Assert.NotNull(episodes[0]);
        TvSeasonEpisodeViewModel firstEpisode = episodes[0];
        Assert.NotNull(firstEpisode.AirDate);
        DateOnly AirDateNotNull = (DateOnly)firstEpisode.AirDate;
        Assert.Equal("10/02/2001", AirDateNotNull.ToString("MM/dd/yyy"));
    }

    [Fact]
    public void TvSeasonViewModel_EmptyDataFields_ReturnEmptyValues()
    {
        // Arrange (continued)

        TmdbWatchProvidersResponseDataModel? tmdbTvSeasonWatchProvidersResponse = TmdbHttpClient.GetWatchProvidersModelFromResponse(tmdbHttpClientTvSeasonWatchProvidersResponse);
        Assert.NotNull(tmdbTvSeasonWatchProvidersResponse);
        
        var tmdbTvSeasonResponseDataModel = new TmdbTvSeasonResponseDataModel
        {
            Id1 = "52599e1d19c295731c089eb9",
            AirDate = "",  // Testing this value
            Episodes = new TmdbTvSeasonEpisodeDataModel[]
            {
                new TmdbTvSeasonEpisodeDataModel {
                    AirDate = "",  // Testing this value
                    EpisodeNumber = 30,
                    EpisodeType = "standard",
                    Id = 949519,
                    Name = "Grave 2",
                    Overview = "Stuff will happen in this episode.",
                    ProductionCode = "6ABB23",
                    Runtime = 43,
                    SeasonNumber = 6,
                    ShowId = 95,
                    StillPath = "/lnyeVvoR1WSsLJqhXzpBn0Us2iJ.jpg",
                    VoteAverage = 8.6,
                    VoteCount = 19,
                    Crew = new TmdbTvSeasonEpisodeCrewDataModel[]
                    {
                        new TmdbTvSeasonEpisodeCrewDataModel {
                            Department = "Writing",
                            Job = "Writer",
                            CreditId = "5253387019c2957940053f6b",
                            Adult = false,
                            Gender = 2,
                            Id = 149520,
                            KnownForDepartment = "Writing",
                            Name = "David Fury",
                            OriginalName = "David Fury",
                            Popularity = 0.4174,
                            ProfilePath = "/4V371yAWCJ1s2cVCamX5eYjMNVc.jpg"
                        }
                    },
                    GuestStars = new TmdbTvSeasonEpisodeGuestStarDataModel[] {}
                }
            },
            Name = "Season 6",
            Networks = new TmdbNetworkDataModel[]
            {
                new TmdbNetworkDataModel {
                    Id = 40,
                    LogoPath = "/333LtWX9Z7H9uRrNcCl1JcTvdpR.png",
                    Name = "UPN",
                    OriginCountry = "US"
                }
            },
            Overview = "Very elated with having Example Character back from the dead, her friends cannot wonder if she may have been in a better place.",
            Id2 = 59470,
            PosterPath = "/aAJLnT7nSD5JaZcyUElyp4dYpmq.jpg",
            SeasonNumber = 6,
            VoteAverage = 7.7
        };

        var tmdbTvSeasonResponseDataModel2 = new TmdbTvSeasonResponseDataModel
        {
            Id1 = "52599e1d19c295731c089eb9",
            AirDate = "N/A",  // Testing this value
            Episodes = new TmdbTvSeasonEpisodeDataModel[]
            {
                new TmdbTvSeasonEpisodeDataModel {
                    AirDate = "N/A",  // Testing this value
                    EpisodeNumber = 31,
                    EpisodeType = "finale",
                    Id = 949520,
                    Name = "Grave 3",
                    Overview = "Stuff will also happen in this episode.",
                    ProductionCode = "6ABB23",
                    Runtime = 43,
                    SeasonNumber = 6,
                    ShowId = 95,
                    StillPath = "/lnyeVvoR1WSsLJqhXzpBn0Us2iJ.jpg",
                    VoteAverage = 8.5,
                    VoteCount = 21,
                    Crew = new TmdbTvSeasonEpisodeCrewDataModel[]
                    {
                        new TmdbTvSeasonEpisodeCrewDataModel {
                            Department = "Writing",
                            Job = "Writer",
                            CreditId = "5253387019c2957940053f6b",
                            Adult = false,
                            Gender = 2,
                            Id = 149520,
                            KnownForDepartment = "Writing",
                            Name = "David Fury",
                            OriginalName = "David Fury",
                            Popularity = 0.4174,
                            ProfilePath = "/4V371yAWCJ1s2cVCamX5eYjMNVc.jpg"
                        }
                    },
                    GuestStars = new TmdbTvSeasonEpisodeGuestStarDataModel[] {}
                }
            },
            Name = "Season 6",
            Networks = new TmdbNetworkDataModel[]
            {
                new TmdbNetworkDataModel {
                    Id = 40,
                    LogoPath = "/333LtWX9Z7H9uRrNcCl1JcTvdpR.png",
                    Name = "UPN",
                    OriginCountry = "US"
                }
            },
            Overview = "Not elated with having Example Character back from the dead, her friends will now wonder if she may have been in a better place.",
            Id2 = 59470,
            PosterPath = "/aAJLnT7nSD5JaZcyUElyp4dYpmq.jpg",
            SeasonNumber = 6,
            VoteAverage = 7.7
        };

        // Act

        TvSeasonViewModel tvSeasonViewModel = new(tmdbTvSeasonResponseDataModel, 
                                                  tmdbTvSeasonWatchProvidersResponse);
        TvSeasonViewModel tvSeasonViewModel2 = new(tmdbTvSeasonResponseDataModel2, 
                                                  tmdbTvSeasonWatchProvidersResponse);
        
        // Assert

        Assert.NotNull(tvSeasonViewModel);

        Assert.Null(tvSeasonViewModel.FirstAirDate);
        Assert.Null(tvSeasonViewModel.Episodes[0].AirDate);

        Assert.NotNull(tvSeasonViewModel2);

        Assert.Null(tvSeasonViewModel2.FirstAirDate);
        Assert.Null(tvSeasonViewModel2.Episodes[0].AirDate);
    }

    [Fact]
    public void TvSeasonViewModel_ValidModelToString_ReturnsCorrectValue()
    {
        // Arrange (continued)

        TmdbTvSeasonResponseDataModel? tmdbTvSeasonResponse = TmdbHttpClient.GetTvSeasonModelFromResponse(tmdbHttpClientTvSeasonResponse);
        Assert.NotNull(tmdbTvSeasonResponse);

        TmdbWatchProvidersResponseDataModel? tmdbTvSeasonWatchProvidersResponse = TmdbHttpClient.GetWatchProvidersModelFromResponse(tmdbHttpClientTvSeasonWatchProvidersResponse);
        Assert.NotNull(tmdbTvSeasonWatchProvidersResponse);

        // Act

        TvSeasonViewModel tvSeasonViewModel = new(tmdbTvSeasonResponse, 
                                                  tmdbTvSeasonWatchProvidersResponse,
                                                  default(Guid));
        
        // Assert
        
        Assert.NotNull(tvSeasonViewModel);

        Assert.Equal(
            "FirstAirDate: 10/02/2001\nEpisodes:\n*****\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 10/02/2001\nEpisodeNumber: 1\nEpisodeType: standard\nTitle: Bargaining (1)\nTmdbOverview: The gang hope to bring Example Character back from the dead. Meanwhile, motorcycle-riding demons discover a robot has been posing as the Example Character.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /q6YimmwstCbajBY7aMl6OsXaRU3.jpg\nDirectors:\n*****\nName: David Grossman\n*****\nWriters:\n*****\nName: Marti Noxon\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 10/02/2001\nEpisodeNumber: 2\nEpisodeType: standard\nTitle: Bargaining (2)\nTmdbOverview: As the Hellions continue to ravage Sunnydale, a feral Example Character claws her way out of her own grave and must come to the aid of her friends.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /cbZCOABOcJJhO9Up05fTRFns0iA.jpg\nDirectors:\n*****\nName: David Grossman\n*****\nWriters:\n*****\nName: David Fury\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 10/09/2001\nEpisodeNumber: 3\nEpisodeType: standard\nTitle: After Life\nTmdbOverview: Example Character and her friends battle a demon that may have hitched a ride with Example Character as she crossed into the world from another dimension.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /wWKXH0RxkzlhQTP7qx2OSv41VV8.jpg\nDirectors:\n*****\nName: David Solomon\n*****\nWriters:\n*****\nName: Jane Espenson\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 10/16/2001\nEpisodeNumber: 4\nEpisodeType: standard\nTitle: Flooded\nTmdbOverview: While trying to get a loan, Example Character runs afoul of three deadbeat sorcerers who are using the otherworldly powers of a demon to rob a bank.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /rIwhEPI6khuOHmDjX0jPgx4buYG.jpg\nDirectors:\n*****\nName: Douglas Petrie\n*****\nWriters:\n*****\nName: Douglas Petrie\n\nName: Jane Espenson\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 10/23/2001\nEpisodeNumber: 5\nEpisodeType: standard\nTitle: Life Serial\nTmdbOverview: Example Character tries to figure out how to support herself and Dawn. Her job search is complicated by Andrew, Jonathan and Warren, who are testing her to find the Example Character's weaknesses.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /ugqRb0G98ypiArQFAb1Wy8d4ziQ.jpg\nDirectors:\n*****\nName: Nick Marck\n*****\nWriters:\n*****\nName: David Fury\n\nName: Jane Espenson\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 10/30/2001\nEpisodeNumber: 6\nEpisodeType: standard\nTitle: All the Way\nTmdbOverview: On Halloween, Dawn and her friend go out to make mischief and impress their crushes, but stumble into real danger. John announces his engagement to Anya, and Tara worries about Jane's reliance on magic.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /upgFsjYce8k4JsTQA6tabkvCCee.jpg\nDirectors:\n*****\nName: David Solomon\n*****\nWriters:\n*****\nName: Steven S. DeKnight\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 11/06/2001\nEpisodeNumber: 7\nEpisodeType: standard\nTitle: Example TV Episode\nTmdbOverview: This episode has a lot of interesting things in it, especially music.\nRuntime: 50\nSeasonNumber: 6\nStillPath: /m6DAoR7I3UAeyjGA5ekLf5KQDfS.jpg\nDirectors:\n*****\nName: Example Creator Martinez\n*****\nWriters:\n*****\nName: Example Creator Martinez\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 11/13/2001\nEpisodeNumber: 8\nEpisodeType: standard\nTitle: Tabula Rasa\nTmdbOverview: While trying to find a way to make Example Character forget about her afterlife experience, Jane inadvertently casts a spell that erases everyone's memories.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /g44MSCA0Z5mA8Yr7arkowa4hDRJ.jpg\nDirectors:\n*****\nName: David Grossman\n*****\nWriters:\n*****\nName: Rebecca Rand Kirshner\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 11/20/2001\nEpisodeNumber: 9\nEpisodeType: standard\nTitle: Smashed\nTmdbOverview: Jane turns Amy the Rat into her old self; Jonathan, Warren and Andrew steal a diamond; and Jimmy discovers something unexpected about Example Character.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /3jUToSvkuHWMtbACIdM7pTE3jqs.jpg\nDirectors:\n*****\nName: Turi Meyer\n*****\nWriters:\n*****\nName: Drew Z. Greenberg\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 11/27/2001\nEpisodeNumber: 10\nEpisodeType: standard\nTitle: Wrecked\nTmdbOverview: Amy introduces Jane to a warlock whose powerful black magic proves addictive; Example Character and Jimmy deal with the aftermath of their night of passion.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /bDjoO4ebG0UYZwJyGLJKBWDt3ad.jpg\nDirectors:\n*****\nName: David Solomon\n*****\nWriters:\n*****\nName: Marti Noxon\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 01/08/2002\nEpisodeNumber: 11\nEpisodeType: standard\nTitle: Gone\nTmdbOverview: The Three Geeks mistakenly turn Example Character invisible, and the Example Character takes some advantage from going unseen.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /rpTt7C5rdut8inmOoNLOSltSo1X.jpg\nDirectors:\n*****\nName: David Fury\n*****\nWriters:\n*****\nName: David Fury\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 01/29/2002\nEpisodeNumber: 12\nEpisodeType: standard\nTitle: Doublemeat Palace\nTmdbOverview: When Example Character gets a job at the Doublemeat Palace, a local fast-food restaurant, she begins to believe that disappearing co-workers and the secret ingredient to the restaurant's hamburger may be connected.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /6fknp0yn5gH00x9NTVitfS7mWqk.jpg\nDirectors:\n*****\nName: Nick Marck\n*****\nWriters:\n*****\nName: Jane Espenson\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 02/05/2002\nEpisodeNumber: 13\nEpisodeType: standard\nTitle: Dead Things\nTmdbOverview: After Jonathan, Andrew, and Warren accidentally kill Warren's ex-girlfriend Katrina, they set Example Character up to make her believe it was she who killed the girl.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /axHu1Jvu4g3oMGVAliNjnLLXv4F.jpg\nDirectors:\n*****\nName: James A. Contner\n*****\nWriters:\n*****\nName: Steven S. DeKnight\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 02/12/2002\nEpisodeNumber: 14\nEpisodeType: standard\nTitle: Older and Far Away\nTmdbOverview: Dawn accidentally puts a spell on Example Character and her friends, trapping them inside the Summer's house with a sword-wielding demon.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /zmRlR0o4jk2Yga5GFzXDOc6usRP.jpg\nDirectors:\n*****\nName: Michael Gershman\n*****\nWriters:\n*****\nName: Drew Z. Greenberg\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 02/26/2002\nEpisodeNumber: 15\nEpisodeType: standard\nTitle: As You Were\nTmdbOverview: Example Character's old boyfriend, Riley Finn, shows up unexpectedly as he tracks a demon about to hatch eggs that could wipe out Sunnydale.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /sqKWT5Yk4rqnh5EJ7RS1sp2UkFH.jpg\nDirectors:\n*****\nName: Douglas Petrie\n*****\nWriters:\n*****\nName: Douglas Petrie\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 03/05/2002\nEpisodeNumber: 16\nEpisodeType: standard\nTitle: Hell's Bells\nTmdbOverview: Anya and John's wedding is thrown into turmoil when a man claiming to be John's future self turns up at the ceremony.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /mlkHAdRrUJ79NtMYnrRcA92oJpD.jpg\nDirectors:\n*****\nName: David Solomon\n*****\nWriters:\n*****\nName: Rebecca Rand Kirshner\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 03/12/2002\nEpisodeNumber: 17\nEpisodeType: standard\nTitle: Normal Again\nTmdbOverview: After being stung by a demon, Example Character finds herself shifting back and forth between the Sunnydale she knows and a psych ward where she is told the last six years have been an elaborate hallucination. Struggling to make sense of either reality, she must decide which to believe.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /A7vOaodA3NihPm6sSSSSNLtBvEO.jpg\nDirectors:\n*****\nName: Rick Rosenthal\n*****\nWriters:\n*****\nName: Diego Gutierrez\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 04/30/2002\nEpisodeNumber: 18\nEpisodeType: standard\nTitle: Entropy\nTmdbOverview: Anya returns to Sunnydale, bent on vengeance on John for leaving her at the altar.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /wf8eWvOomS7nXzxl01lodyyhWak.jpg\nDirectors:\n*****\nName: James A. Contner\n*****\nWriters:\n*****\nName: Drew Z. Greenberg\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 05/07/2002\nEpisodeNumber: 19\nEpisodeType: standard\nTitle: Seeing Red\nTmdbOverview: Jane and Tara delight in their renewed relationship. The Trio arm themselves with an artifact of great power and face off again with the Example Character. Jimmy's obsession with Example Character drives him further than ever.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /srLZ73oAYc4vhb5s9SPH2VGUWkH.jpg\nDirectors:\n*****\nName: Michael Gershman\n*****\nWriters:\n*****\nName: Steven S. DeKnight\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 05/14/2002\nEpisodeNumber: 20\nEpisodeType: standard\nTitle: Villains\nTmdbOverview: A vengeful Jane uses her enormous power to track down Warren, despite Example Character's strong feelings about targeting humans.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /dUS5olJiGdULJqBpioq1OLdrqJu.jpg\nDirectors:\n*****\nName: David Solomon\n*****\nWriters:\n*****\nName: Marti Noxon\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 05/21/2002\nEpisodeNumber: 21\nEpisodeType: standard\nTitle: Two to Go\nTmdbOverview: Fueled by black magic, Jane targets Andrew and Jonathan, leading to a battle between Example Character and Jane; Jimmy fights an unstoppable foe.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /tyFqwqILQBiDPCbIsJWqsSpR9AH.jpg\nDirectors:\n*****\nName: Bill L. Norton\n*****\nWriters:\n*****\nName: Douglas Petrie\n\nID: 00000000-0000-0000-0000-000000000000\nAirDate: 05/21/2002\nEpisodeNumber: 22\nEpisodeType: finale\nTitle: Grave\nTmdbOverview: Example Character 6 arrives to face Jane, armed with powerful borrowed magic. Jane, overwhelmed by power and grief, plans a ritual to put the world out of its misery.\nRuntime: 43\nSeasonNumber: 6\nStillPath: /lnyeVvoR1WSsLJqhXzpBn0Us2iJ.jpg\nDirectors:\n*****\nName: James A. Contner\n*****\nWriters:\n*****\nName: David Fury\n*****\nName: Season 6\nNetworks:\n*****\nID: 00000000-0000-0000-0000-000000000000\nLogoPath: /333LtWX9Z7H9uRrNcCl1JcTvdpR.png\nName: UPN\nOriginCountry: US\n*****\nTmdbOverview: Elated with having Example Character back from the dead, her friends never wonder if she may have been in a better place.\nPosterPath: /aAJLnT7nSD5JaZcyUElyp4dYpmq.jpg\nSeasonNumber: 6\nWatchProvidersBuy:\n*****\nID: 00000000-0000-0000-0000-000000000000\nLogoPath: /qR6FKvnPBx2O37FDg8PNM7efwF3.jpg\nProviderName: Amazon Video\nDisplayPriority: 7\n\nID: 00000000-0000-0000-0000-000000000000\nLogoPath: /SPnB1qiCkYfirS2it3hZORwGVn.jpg\nProviderName: Apple TV Store\nDisplayPriority: 8\n\nID: 00000000-0000-0000-0000-000000000000\nLogoPath: /8z7rC8uIDaTM91X0ZfkRf04ydj2.jpg\nProviderName: Google Play Movies\nDisplayPriority: 17\n\nID: 00000000-0000-0000-0000-000000000000\nLogoPath: /19fkcOz0xeUgCVW8tO85uOYnYK9.jpg\nProviderName: Fandango At Home\nDisplayPriority: 35\n*****\nWatchProvidersFlatrate:\n*****\nID: 00000000-0000-0000-0000-000000000000\nLogoPath: /bxBlRPEPpMVDc4jMhSrTf2339DW.jpg\nProviderName: Hulu\nDisplayPriority: 6\n*****\nWatchProvidersRent:\n*****\n\n*****\nNumberOfEpisodes: 22"
                , tvSeasonViewModel.ToString());
    }
}
