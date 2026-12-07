using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Endalor.Core.Common.Json
{
    /// <summary>
    /// Строгое чтение JSON-данных ядра поверх Newtonsoft (ADR 0005): без дат и double, повторные и неизвестные
    /// поля — ошибка, у ошибки строка и колонка файла. Ошибку создаёт вызывающий (свой тип исключения на формат).
    /// </summary>
    internal sealed class StrictJson
    {
        private readonly Func<string, int, int, Exception> _createError;

        public StrictJson(Func<string, int, int, Exception> createError)
        {
            _createError = createError ?? throw new ArgumentNullException(nameof(createError));
        }

        public JObject ParseObject(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            var settings = new JsonLoadSettings
            {
                LineInfoHandling = LineInfoHandling.Load,
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                CommentHandling = CommentHandling.Ignore,
            };

            try
            {
                using (var reader = new JsonTextReader(new StringReader(text)))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    reader.FloatParseHandling = FloatParseHandling.Decimal;

                    JToken root = JToken.ReadFrom(reader, settings);

                    while (reader.Read())
                    {
                        if (reader.TokenType != JsonToken.Comment)
                            throw Fail("лишние данные после конца документа", reader.LineNumber, reader.LinePosition);
                    }

                    if (root.Type != JTokenType.Object)
                        throw Fail("ожидается объект { ... }", root);

                    return (JObject)root;
                }
            }
            catch (JsonReaderException exception)
            {
                throw Fail("неверный JSON: " + FirstSentence(exception.Message), exception.LineNumber, exception.LinePosition);
            }
        }

        /// <summary>Проверить, что в объекте нет полей кроме перечисленных.</summary>
        public void AllowOnly(JObject obj, string path, params string[] names)
        {
            var allowed = new HashSet<string>(names, StringComparer.Ordinal);

            foreach (JProperty property in obj.Properties())
            {
                if (!allowed.Contains(property.Name))
                    throw Fail($"{path}: неизвестное поле \"{property.Name}\". Допустимые: {string.Join(", ", names)}", property);
            }
        }

        public JToken Require(JObject obj, string path, string name)
        {
            JToken token = obj[name];

            if (token == null)
                throw Fail($"{path}: нет обязательного поля \"{name}\"", obj);

            return token;
        }

        public int RequireInt(JObject obj, string path, string name, int min, int max = int.MaxValue)
        {
            JToken token = Require(obj, path, name);

            if (token.Type != JTokenType.Integer)
                throw Fail($"{path}.{name}: ожидается целое число", token);

            object raw = ((JValue)token).Value;

            if (!(raw is long value) || value < min || value > max)
            {
                string range = max == int.MaxValue ? $"не меньше {min}" : $"от {min} до {max}";
                throw Fail($"{path}.{name}: значение {token} вне диапазона ({range})", token);
            }

            return (int)value;
        }

        public string RequireString(JObject obj, string path, string name)
        {
            JToken token = Require(obj, path, name);

            if (token.Type != JTokenType.String)
                throw Fail($"{path}.{name}: ожидается строка", token);

            return (string)token;
        }

        public JArray RequireArray(JObject obj, string path, string name)
        {
            JToken token = Require(obj, path, name);

            if (token.Type != JTokenType.Array)
                throw Fail($"{path}.{name}: ожидается массив [ ... ]", token);

            return (JArray)token;
        }

        public JObject AsObject(JToken token, string path)
        {
            if (token.Type != JTokenType.Object)
                throw Fail($"{path}: ожидается объект {{ ... }}", token);

            return (JObject)token;
        }

        public Exception Fail(string reason, JToken at)
        {
            var info = (IJsonLineInfo)at;
            return info.HasLineInfo() ? Fail(reason, info.LineNumber, info.LinePosition) : Fail(reason, 0, 0);
        }

        public Exception Fail(string reason, int line, int column) => _createError(reason, line, column);

        private static string FirstSentence(string message)
        {
            int end = message.IndexOf(". ", StringComparison.Ordinal);
            return end < 0 ? message : message.Substring(0, end);
        }
    }
}
