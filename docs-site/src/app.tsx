import { lazy, Suspense, useEffect } from "react";
import { BrowserRouter, Route, Routes, useLocation } from "react-router-dom";
import { SiteFooter } from "./components/layout/site-footer";
import { SiteHeader } from "./components/layout/site-header";
import { ToastProvider } from "./components/ui/toast";
import { Spinner } from "./components/ui/spinner";
import { docsBySlug } from "./content/docs";
import { getEntry } from "./gallery/registry";
import { ThemeProvider } from "./lib/theme";
import { HomePage } from "./pages/home";

const GalleryPage = lazy(() => import("./pages/gallery").then((module) => ({ default: module.GalleryPage })));
const ComponentPage = lazy(() => import("./pages/component-detail").then((module) => ({ default: module.ComponentPage })));
const DocsPage = lazy(() => import("./pages/docs").then((module) => ({ default: module.DocsPage })));
const NotFoundPage = lazy(() => import("./pages/not-found").then((module) => ({ default: module.NotFoundPage })));

function ScrollToTop() {
	const { pathname, hash } = useLocation();
	useEffect(() => {
		if (!hash) window.scrollTo({ top: 0, behavior: "auto" });
	}, [pathname, hash]);
	return null;
}

function useDocumentTitle() {
	const { pathname } = useLocation();
	useEffect(() => {
		const parts = pathname.split("/").filter(Boolean);
		let title = "Kern — a language that fits in your head";
		if (parts[0] === "components") {
			const entry = getEntry(parts[1]);
			title = entry ? `${entry.name} — Kern components` : parts[1] ? "Not found — Kern" : "Component gallery — Kern";
		} else if (parts[0] === "docs") {
			const page = parts[1] ? docsBySlug.get(parts[1]) : docsBySlug.get("");
			title = page ? `${page.title} — Kern docs` : "Not found — Kern";
		} else if (pathname !== "/") {
			title = "Not found — Kern";
		}
		document.title = title;
	}, [pathname]);
}

function Loading() {
	return (
		<div className="flex min-h-[50vh] items-center justify-center">
			<Spinner size="lg" />
		</div>
	);
}

function AnimatedRoutes() {
	const location = useLocation();
	useDocumentTitle();
	return (
		<div key={location.pathname} className="animate-rise">
			<Suspense fallback={<Loading />}>
				<Routes location={location}>
					<Route path="/" element={<HomePage />} />
					<Route path="/docs" element={<DocsPage index />} />
					<Route path="/docs/:slug" element={<DocsPage />} />
					<Route path="/components" element={<GalleryPage />} />
					<Route path="/components/:slug" element={<ComponentPage />} />
					<Route path="*" element={<NotFoundPage />} />
				</Routes>
			</Suspense>
		</div>
	);
}

export function App() {
	return (
		<ThemeProvider>
			<ToastProvider>
				<BrowserRouter>
					<ScrollToTop />
					<a
						href="#main"
						className="sr-only z-[200] rounded-lg bg-brand px-3 py-2 text-sm font-medium text-brand-ink focus:not-sr-only focus:fixed focus:left-4 focus:top-4"
					>
						Skip to content
					</a>
					<div className="flex min-h-screen flex-col">
						<SiteHeader />
						<main id="main" className="flex-1">
							<AnimatedRoutes />
						</main>
						<SiteFooter />
					</div>
				</BrowserRouter>
			</ToastProvider>
		</ThemeProvider>
	);
}
