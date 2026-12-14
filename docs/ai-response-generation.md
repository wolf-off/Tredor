# Сценарий: ИИ при формировании ответа (и весь конвейер)

Сервер: `server/Controllers/ResponsesController.cs`.
Утилита извлечения текста: `server/Util/FileTextExtractor.cs`.

ИИ (YandexGPT) используется на этапе **проверки ответа**: по постановке задания,
тексту ответа, инструкции и файлам-вложениям формируется ответ ученику
(`response.remarks`). Используется **function calling** (tool calls) — публичный
сервер не нужен, весь цикл выполняется на сервере.

## Конфигурация

Секция `YandexAgent` в `server/appsettings.json`:

- `ApiKey` — ключ API.
- `ModelUri` — `gpt://<folder-id>/yandexgpt/latest`.
- `CompletionUrl` — `https://llm.api.cloud.yandex.net/foundationModels/v1/completion`.

Секция `Smtp` — для отправки ответа ученику (`Host`, `Port`, `UseSsl`, `Email`, `Password`).

## Общий конвейер (весь сценарий)

1. **Синхронизация почты** (`server/Services/SyncService.cs`): по IMAP читаются
   письма из папок предметов с `sync=true`; письма с ключевым словом задания в теме
   превращаются в `response`; письмо сохраняется как `.eml` в
   `Data/Works/<папка>/<ключевое-слово>/<response_id>.eml`.
2. **Дашборд «Сообщения»** показывает ожидающие ответы (`response` без `remarks`).
3. **Страница ответа** (`/responses/:id`) показывает текст письма и вложения,
   привязанное задание, параметры ученика и артефакты.
4. **Проверка (ИИ)** — кнопка «Запустить обработку» → `POST /api/responses/{id}/process`.
5. **Ответ ученику** — результат агента попадает в `response.agent_remarks`
   («Ответ железяки»); преподаватель пишет финальный текст в `response.remarks`
   («Ответ ученику») и отправляет (`POST /api/responses/{id}/reply`): письмо уходит
   ученику по SMTP, затем `send_status = sent`.

## Поток проверки (function calling)

Эндпоинт: `POST /api/responses/{id}/process`.

1. `Process` загружает `response` + `work` (постановка, инструкция).
2. Собирается контекст `BuildContext`: постановка, инструкция, текст письма,
   список вложений (имя/тип/индекс) и `response_id`. Перед отправкой в постановку
   и инструкцию подставляются значения параметров ученика: места вставки
   обозначаются `{{имя_параметра}}` (имя из `work_key_field.name`), значение
   берётся из `work_key_field_value` для конкретного ученика (`LoadKeyFieldValuesAsync`,
   `ApplyKeyFieldValues`).
3. `RunAgentAsync` ведёт цикл (до 10 итераций):
   - `CallCompletionAsync` шлёт `messages` (system + user + история) и `tools`
     (функция `get_attachment_text` с параметрами `response_id`, `attachment_index`).
   - Модель возвращает либо финальный `text`, либо `toolCallList.toolCalls[]`.
   - Если есть tool calls: `ExecuteToolAsync` вызывает `get_attachment_text` →
     `LoadAttachmentTextAsync` читает вложение из `.eml`, `FileTextExtractor`
     извлекает текст (PDF → PdfPig, DOCX → DocumentFormat.OpenXml, текст → текст).
   - Извлечённый текст сохраняется в `agent_file_text`.
   - Результат отправляется обратно сообщением `role: "assistant"` +
     `toolResultList.toolResults[].functionResult.{name, content}`.
4. Итоговый ответ сохраняется в `agent_answer` и `response.agent_remarks`
   («Ответ железяки»). Поле `response.remarks` («Ответ ученику») остаётся пустым
   до тех пор, пока преподаватель не заполнит его.

## Формат function calling (YandexGPT)

Допустимые роли сообщений: `system`, `user`, `assistant` (роли `tool` нет).

- Запрос: `tools = [{ function: { name, description, parameters (JSON Schema) } }]`.
- Ответ модели (tool calls): `message.toolCallList.toolCalls[].functionCall.{name, arguments}`
  (`arguments` — JSON-объект), `status = ALTERNATIVE_STATUS_TOOL_CALLS`.
- Ответ модели (финал): `message.text`, `status = ALTERNATIVE_STATUS_FINAL`.
- Отправка результата: `{ role: "assistant", toolResultList: { toolResults:
  [{ functionResult: { name, content } }] } }`.

Точные структуры — в `ResponsesController`: `BuildTools`, `ExtractToolCalls`,
`CreateToolCallsMessage`, `CreateToolResultMessage`.

## Ключевые точки для изменений

- Формат tool calling (`toolCallList`/`toolResultList`, роли) — если меняется API
  YandexGPT, править `ResponsesController`.
- Извлечение текста из файлов — `FileTextExtractor` (PDF/DOCX/text).
- Системный промпт агента — `ResponsesController.AgentSystemPrompt`.
- Журналирование вызовов модели — логи `YandexGPT запрос` / `YandexGPT ответ` /
  `Инструмент ... вызван/вернул`.
- Хранение результатов — таблицы `agent_file_text`, `agent_answer`.
- Подробнее об интеграции Yandex — `docs/yandex-ai-studio-agent.md`.
