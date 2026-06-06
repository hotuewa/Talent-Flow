# Zasady współpracy (Contributing Guidelines)

Dzięki za chęć rozwoju projektu FlowTasg! Poniżej znajdują się zasady, które pomogą nam utrzymać porządek w kodzie i uniknąć konfliktów.

## 🌳 1. Git Flow (Praca z gałęziami)

Nie pracujemy bezpośrednio na branchu `main`!

1.  **Zaktualizuj swoje repozytorium:**
    Zawsze przed rozpoczęciem pracy pobierz najnowsze zmiany:
    ```bash
    git checkout main
    git pull origin main
    ```
2.  **Stwórz nowy branch:**
    Nazywamy branche wg schematu: `typ/krótki-opis`.
    * `feature/nowy-formularz`
    * `fix/naprawa-logowania`
    * `docs/aktualizacja-readme`
    
    ```bash
    git checkout -b feature/nazwa-funkcji
    ```

## 💬 2. Commit Messages (Wiadomości zmian)

Staramy się pisać po angielsku używając konwencji **Conventional Commits**:

Schemat: `typ: co zostało zrobione`

Typy:
* `feat`: Nowa funkcjonalność (np. `feat: add login page`)
* `fix`: Naprawa błędu (np. `fix: correct user id validation`)
* `ui`: Zmiany tylko w wyglądzie/CSS
* `docs`: Zmiany w dokumentacji
* `refactor`: Zmiany w kodzie nie wpływające na działanie (sprzątanie)

Przykład:
> `feat: add Drag and Drop support for tasks`

## 🚀 3. Pull Requests (Wrzucanie zmian)

1.  Wypchnij branch na serwer: `git push origin feature/twoja-nazwa`.
2.  Stwórz **Pull Request (PR)** na GitHubie do brancha `main`.
3.  **Code Review:** Co najmniej jedna osoba musi zatwierdzić zmiany (dać "Approve").
4.  Dopiero po akceptacji klikamy "Squash and Merge".

## 💻 4. Standardy Kodu

### Backend (.NET / C#)
* Stosujemy **PascalCase** dla nazw metod i klas (`CalculateTax`).
* Stosujemy **camelCase** dla zmiennych lokalnych i parametrów (`userId`).
* Interfejsy zaczynamy od "I" (`IUserService`).
* Nie wrzucamy haseł ani connection stringów do kodu! (Używamy `appsettings.Development.json` lub User Secrets).

### Frontend (React / TS)
* Komponenty nazywamy **PascalCase** (`TaskCard.tsx`).
* Funkcje pomocnicze i hooki **camelCase** (`useAuth`, `formatDate`).
* Używamy TypeScript - unikamy typu `any` jak ognia! 🔥
* Pliki umieszczamy w folderach domenowych, np. `features/auth/components`.

---