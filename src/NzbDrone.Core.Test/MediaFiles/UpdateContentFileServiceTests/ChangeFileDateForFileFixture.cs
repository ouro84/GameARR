using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.UpdateContentFileServiceTests
{
    [TestFixture]
    public class ChangeFileDateForFileFixture : CoreTest<UpdateContentFileService>
    {
        private readonly DateTime _veryOldReleaseDate = new(1965, 01, 01, 0, 0, 0, 512, 512, DateTimeKind.Utc);
        private DateTime _lastWrite = new(2025, 07, 27, 12, 0, 0, 512, 512, DateTimeKind.Utc);
        private Game _game;
        private ContentFile _contentFile;
        private string _gameFolder;
        private List<Content> _contents;

        [SetUp]
        public void Setup()
        {
            _gameFolder = @"C:\Test\TV\Game Title".AsOsAgnostic();

            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Path = _gameFolder)
                                     .Build();

            _contents = Builder<Content>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.ReleaseDate = _lastWrite.AddDays(2))
                                        .Build()
                                        .ToList();

            _contentFile = Builder<ContentFile>.CreateNew()
                                               .With(f => f.Path = Path.Combine(_game.Path, "Port 1", "Game Title - Content.mkv").AsOsAgnostic())
                                               .With(f => f.RelativePath = @"Port 1\Game Title - Content.mkv".AsOsAgnostic())
                                               .Build();

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileGetLastWrite(_contentFile.Path))
                .Returns(() => _lastWrite);

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileSetLastWriteTime(_contentFile.Path, It.IsAny<DateTime>()))
                .Callback<string, DateTime>((path, dateTime) =>
                {
                    _lastWrite = dateTime.Kind == DateTimeKind.Utc
                        ? dateTime
                        : dateTime.ToUniversalTime();
                });

            Mocker.GetMock<IConfigService>()
                .Setup(x => x.FileDate)
                .Returns(FileDateType.LocalReleaseDate);
        }

        [Test]
        public void should_change_date_once_only()
        {
            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);

            Subject.ChangeFileDateForFile(_contentFile, _game, _contents);
            Subject.ChangeFileDateForFile(_contentFile, _game, _contents);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_contentFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_contentFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_contents[0].ReleaseDate.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_clamp_mtime_on_posix()
        {
            PosixOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _contents[0].ReleaseDate = _veryOldReleaseDate;

            Subject.ChangeFileDateForFile(_contentFile, _game, _contents);
            Subject.ChangeFileDateForFile(_contentFile, _game, _contents);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_contentFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_contentFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(DateTimeExtensions.EpochTime.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_not_clamp_mtime_on_windows()
        {
            WindowsOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _contents[0].ReleaseDate = _veryOldReleaseDate;

            Subject.ChangeFileDateForFile(_contentFile, _game, _contents);
            Subject.ChangeFileDateForFile(_contentFile, _game, _contents);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_contentFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_contentFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_contents[0].ReleaseDate.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }
    }
}
