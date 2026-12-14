import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";

type Theme = "dark" | "light";

type ThemeContextValue = {
	theme: Theme;
	toggle: () => void;
	setTheme: (theme: Theme) => void;
};

const ThemeContext = createContext<ThemeContextValue | null>(null);

function readTheme(): Theme {
	if (typeof window === "undefined") return "dark";
	const saved = window.localStorage.getItem("kern-theme");
	return saved === "light" ? "light" : "dark";
}

export function ThemeProvider({ children }: { children: ReactNode }) {
	const [theme, setThemeState] = useState<Theme>(readTheme);

	useEffect(() => {
		const root = document.documentElement;
		root.classList.toggle("dark", theme === "dark");
		root.style.colorScheme = theme;
		window.localStorage.setItem("kern-theme", theme);
		const meta = document.querySelector('meta[name="theme-color"]');
		if (meta) meta.setAttribute("content", theme === "dark" ? "#07080a" : "#f7f8f8");
	}, [theme]);

	const setTheme = useCallback((next: Theme) => setThemeState(next), []);
	const toggle = useCallback(() => setThemeState((prev) => (prev === "dark" ? "light" : "dark")), []);

	const value = useMemo(() => ({ theme, toggle, setTheme }), [theme, toggle, setTheme]);

	return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme() {
	const context = useContext(ThemeContext);
	if (!context) throw new Error("useTheme must be used inside <ThemeProvider>");
	return context;
}
