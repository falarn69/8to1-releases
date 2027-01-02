<p align="center">
  <img src="docs/images/banner.png" width="100%" alt="8to1 Launcher — лиса у домика на закате">
</p>

<p align="center">
  <strong>Лаунчер для Minecraft Java Edition на Windows</strong><br>
  Собери моды под свой мир, сверь сборку с друзьями и загляни в гости к лисе.
</p>

<p align="center">
  <a href="https://github.com/falarn69/8to1-releases/releases/download/v0.16.1/8to1-Setup-0.16.1-x64.msi"><img src="docs/images/download.png" width="324" alt="Скачать 8to1 для Windows"></a><br>
  <strong>0.16.1 Beta</strong> · Windows 10 и 11 · x64 · MSI · 60 МБ
</p>

<p align="center">
  <a href="https://github.com/falarn69/8to1-releases/releases">Все выпуски</a> ·
  <a href="https://github.com/falarn69/8to1-releases/releases/download/v0.16.1/SHA256SUMS.txt">SHA-256</a> ·
  <a href="docs/guide.md">Руководство</a> ·
  <a href="https://github.com/falarn69/8to1-releases/issues/new/choose">Обратная связь</a> ·
  <a href="https://github.com/falarn69/8to1-releases/discussions">Обсуждения</a>
</p>

[![Главный экран 8to1 с зимним пейзажем и входом в домик](docs/images/home.png)](docs/images/home.png)

## Первая сборка

1. Скачай [установщик для Windows](https://github.com/falarn69/8to1-releases/releases/download/v0.16.1/8to1-Setup-0.16.1-x64.msi) и запусти его. Если обновляешься, сначала закрой игру и лаунчер. Компоненты .NET уже в комплекте.
2. Открой **Мои сборки → Создать сборку**. Выбери версию Minecraft и загрузчик. Можно начать с Vanilla или выбрать Fabric, Forge либо NeoForge.
3. Открой сборку, нажми **Моды → + Добавить** и выбери моды в каталоге. Вернись в сборку, скачай выбранные файлы и нажми **Играть**.

Уже есть сборка? Импортируй файл `.mrpack` или выбери готовый набор в **Сборках Modrinth**. У каждой сборки свои миры, моды и настройки.

> **О бете.** Файлы Minecraft в установщик не входят. Вход Microsoft пока недоступен. Локальный профиль не даёт доступа к Realms и серверам с обязательной проверкой аккаунта. Установщик пока без цифровой подписи.

## Что умеет 8to1

| Возможность | Как пользоваться |
|---|---|
| **Подбор модов** | В «Моих сборках» нажми «Собрать за меня». Укажи, что хочется добавить в игру, и отредактируй предложенный список перед загрузкой. |
| **Игра с друзьями** | Отправь группе список модов. В лобби нажми «Сверить», чтобы увидеть различия в версиях игры, загрузчика, модов и шейдеров. |
| **Диагностика вылетов** | В управлении сборкой открой «Диагностику». Проверь возможные причины вылета и подготовь короткий отчёт. |
| **Домик лисы** | Нажми на дверь на главном экране. Обставь комнату, отправь лису в экспедицию и собери коллекцию из 56 находок. |

<p align="center">
  <a href="docs/images/catalog.png"><img src="docs/images/catalog.png" width="49%" alt="Каталог модов с выбором сборки и версии"></a>
  <a href="docs/images/house-art.png"><img src="docs/images/house-art.png" width="49%" alt="Домик лисы с гардеробом и экспедициями"></a>
</p>

<details>
<summary><strong>Как поиграть с лисой?</strong></summary>

В домике открой **Мини-игры**. На рыбалке дождись поклёвки и подсеки рыбу. В раскопках ищи пары предметов, а на поисках клада следи за подсказками лисы.

В разделе **Фото и звук** переключай детализацию между 16×, 32× и 64×. Чтобы показать комнату другу, открой **В гости** и отправь открытку.

![Мини-игра «Рыбалка»](docs/images/fish160.png)

</details>

<details>
<summary><strong>Как обновиться и сохранить миры?</strong></summary>

Открой **Настройки → Обновления** или скачай MSI со [страницы выпусков](https://github.com/falarn69/8to1-releases/releases). Сохрани копии важных миров, закрой игру и 8to1, затем запусти установщик. Предыдущую MSI-версию можно оставить установленной.

</details>

<details>
<summary><strong>Как собрать лаунчер из исходников?</strong></summary>

На Windows x64 установи .NET SDK 10 и выполни в корне репозитория

```powershell
dotnet build src/Launcher/LauncherLab.csproj -c Release
```

Для создания установщика понадобятся PowerShell 7 и WiX 5. [Подробнее о сборке](docs/guide.md#сборка-из-исходников).

</details>

---

## Обратная связь

[Сообщить об ошибке](https://github.com/falarn69/8to1-releases/issues/new?template=bug.yml) · [Предложить функцию](https://github.com/falarn69/8to1-releases/issues/new?template=idea.yml) · [Задать вопрос](https://github.com/falarn69/8to1-releases/issues/new?template=question.yml)

В [обсуждениях](https://github.com/falarn69/8to1-releases/discussions) можно показать свой домик, поделиться сборкой и обсудить обновления. Перед публикацией проверь, что на снимках нет личных данных.

---

8to1 — независимый проект. Mojang и Microsoft не участвуют в его разработке.

[GPL-3.0-only](LICENSE) · [Сторонние компоненты](src/Launcher/ThirdParty.txt) · [Обратная связь](https://github.com/falarn69/8to1-releases/issues)
