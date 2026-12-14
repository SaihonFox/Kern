export type Locale = "en" | "ru";

/**
 * All site chrome strings live here so a second locale can be added without
 * touching components. Content pages carry their own copy in `content/`.
 */
const en = {
	brand: "Kern",
	navDocs: "Docs",
	navComponents: "Components",
	navPlayground: "Playground",
	navChangelog: "Changelog",
	search: "Search",
	searchPlaceholder: "Search docs and components…",
	searchEmpty: "Nothing found. Try another word.",
	searchHint: "Navigate",
	searchSelect: "Open",
	searchClose: "Close",
	themeLight: "Light theme",
	themeDark: "Dark theme",
	skipToContent: "Skip to content",
	menu: "Menu",
	onThisPage: "On this page",
	previous: "Previous",
	next: "Next",
	editOnGithub: "Edit on GitHub",
	backToGallery: "All components",
	example: "Example",
	preview: "Preview",
	code: "Code",
	copy: "Copy",
	copied: "Copied",
	props: "Props",
	propName: "Prop",
	propType: "Type",
	propDefault: "Default",
	propDescription: "Description",
	comingSoon: "In progress",
	builtWith: "Built with",
	footerDocs: "Documentation",
	footerProject: "Project",
	footerCommunity: "Community",
	footerRights: "MIT licensed. Built from the Kern specification.",
} as const;

const ru: Partial<Record<keyof typeof en, string>> = {
	brand: "Kern",
	navDocs: "Документация",
	navComponents: "Компоненты",
	search: "Поиск",
	themeLight: "Светлая тема",
	themeDark: "Тёмная тема",
	preview: "Просмотр",
	code: "Код",
	copy: "Копировать",
	copied: "Скопировано",
	props: "Параметры",
	example: "Пример",
	onThisPage: "На этой странице",
};

const dictionaries = { en, ru };

let current: Locale = "en";

export function setLocale(locale: Locale) {
	current = locale;
}

export function getLocale(): Locale {
	return current;
}

export type MessageKey = keyof typeof en;

export function t(key: MessageKey): string {
	const dict = dictionaries[current];
	return (dict as Partial<Record<MessageKey, string>>)[key] ?? en[key];
}
