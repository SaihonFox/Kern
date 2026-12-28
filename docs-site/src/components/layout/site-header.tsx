import { AnimatePresence, motion } from "motion/react";
import { BookOpen, Boxes, History, Menu, Search, X } from "lucide-react";
import { useEffect, useState } from "react";
import { Link, NavLink, useLocation } from "react-router-dom";
import { cn } from "../../lib/cn";
import { ThemeToggle } from "./theme-toggle";
import { CommandPalette } from "./command-palette";
import { Logo } from "./logo";
import { Kbd } from "../ui/kbd";

const links = [
	{ to: "/docs", label: "Docs", icon: BookOpen },
	{ to: "/docs/api", label: "API", icon: BookOpen },
	{ to: "/docs/examples", label: "Examples", icon: Boxes },
	{ to: "/components", label: "Components", icon: Boxes },
	{ to: "/docs/changelog", label: "Changelog", icon: History },
];

function isMac() {
	return typeof navigator !== "undefined" && /mac|iphone|ipad/i.test(navigator.platform);
}

export function SiteHeader() {
	const [paletteOpen, setPaletteOpen] = useState(false);
	const [menuOpen, setMenuOpen] = useState(false);
	const location = useLocation();
	const [modifier, setModifier] = useState("Ctrl");

	useEffect(() => {
		setModifier(isMac() ? "⌘" : "Ctrl");
	}, []);

	useEffect(() => {
		const onKey = (event: KeyboardEvent) => {
			if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === "k") {
				event.preventDefault();
				setPaletteOpen((value) => !value);
			}
		};
		window.addEventListener("keydown", onKey);
		return () => window.removeEventListener("keydown", onKey);
	}, []);

	useEffect(() => {
		setMenuOpen(false);
	}, [location.pathname]);

	return (
		<>
			<header className="sticky top-0 z-50 border-b border-line/80 glass">
				<div className="container-page flex h-14 items-center gap-3">
					<Logo />
					<nav className="ml-4 hidden items-center gap-1 md:flex" aria-label="Main">
						{links.map((link) => (
							<NavLink
								key={link.to}
								to={link.to}
								end={link.to === "/docs"}
								className={({ isActive }) =>
									cn(
										"relative rounded-md px-3 py-1.5 text-[13px] font-medium transition-colors",
										isActive ? "text-ink" : "text-muted hover:text-ink",
									)
								}
							>
								{({ isActive }) => (
									<span className="relative">
										{link.label}
										{isActive && (
											<motion.span
												layoutId="nav-active"
												className="absolute -bottom-[9px] left-0 right-0 h-0.5 rounded-full bg-brand"
												transition={{ type: "spring", stiffness: 420, damping: 34 }}
											/>
										)}
									</span>
								)}
							</NavLink>
						))}
					</nav>

					<div className="ml-auto flex items-center gap-2">
						<button
							type="button"
							onClick={() => setPaletteOpen(true)}
							className="group flex h-9 items-center gap-2 rounded-lg border border-line bg-surface-2 px-2.5 text-[13px] text-muted transition-colors hover:border-line-strong hover:text-ink"
						>
							<Search className="size-3.5" />
							<span className="hidden sm:inline">Search</span>
							<span className="hidden items-center gap-0.5 sm:flex">
								<Kbd className="bg-canvas">{modifier}</Kbd>
								<Kbd className="bg-canvas">K</Kbd>
							</span>
						</button>
						<ThemeToggle />
						<button
							type="button"
							onClick={() => setMenuOpen((value) => !value)}
							aria-label="Toggle menu"
							aria-expanded={menuOpen}
							className="inline-flex size-9 items-center justify-center rounded-lg border border-line bg-surface-2 text-ink-soft md:hidden"
						>
							{menuOpen ? <X className="size-4" /> : <Menu className="size-4" />}
						</button>
					</div>
				</div>

				<AnimatePresence>
					{menuOpen && (
						<motion.nav
							initial={{ height: 0, opacity: 0 }}
							animate={{ height: "auto", opacity: 1 }}
							exit={{ height: 0, opacity: 0 }}
							transition={{ duration: 0.22, ease: "easeOut" }}
							className="overflow-hidden border-t border-line md:hidden"
							aria-label="Mobile"
						>
							<div className="container-page flex flex-col gap-1 py-3">
								{links.map((link) => (
									<NavLink
										key={link.to}
										to={link.to}
										className={({ isActive }) =>
											cn(
												"flex items-center gap-2 rounded-lg px-3 py-2 text-sm",
												isActive ? "bg-surface-2 text-ink" : "text-muted hover:text-ink",
											)
										}
									>
										<link.icon className="size-4" />
										{link.label}
									</NavLink>
								))}
								<Link to="/docs/quickstart" className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-muted hover:text-ink">
									Quick start
								</Link>
							</div>
						</motion.nav>
					)}
				</AnimatePresence>
			</header>
			<CommandPalette open={paletteOpen} onClose={() => setPaletteOpen(false)} />
		</>
	);
}
