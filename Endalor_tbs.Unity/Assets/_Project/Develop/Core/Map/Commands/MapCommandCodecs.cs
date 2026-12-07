using Endalor.Core.Common.Journal;

namespace Endalor.Core.Map.Commands
{
    /// <summary>
    /// Имена команд карты в журнале. Имена и поля — часть формата файла журнала: не менять без новой версии формата.
    /// </summary>
    public static class MapCommandCodecs
    {
        public static CommandCodecs Create()
        {
            var codecs = new CommandCodecs();

            codecs.Add<MoveHeroCommand>("MoveHero",
                (command, target) =>
                {
                    target["x"] = command.Target.X;
                    target["y"] = command.Target.Y;
                },
                (fields, path, json) => new MoveHeroCommand(new GridPos(
                    json.RequireInt(fields, path, "x", int.MinValue),
                    json.RequireInt(fields, path, "y", int.MinValue))),
                "x", "y");

            codecs.Add<HeroStepCommand>("HeroStep", (command, target) => { }, (fields, path, json) => new HeroStepCommand());
            codecs.Add<StopHeroCommand>("StopHero", (command, target) => { }, (fields, path, json) => new StopHeroCommand());
            codecs.Add<ResumeHeroCommand>("ResumeHero", (command, target) => { }, (fields, path, json) => new ResumeHeroCommand());
            codecs.Add<EndDayCommand>("EndDay", (command, target) => { }, (fields, path, json) => new EndDayCommand());

            return codecs;
        }
    }
}
