import { dataEntries } from "./entries/data";
import { feedbackEntries } from "./entries/feedback";
import { foundationEntries } from "./entries/foundation";
import { inputEntries } from "./entries/inputs";
import { navigationEntries } from "./entries/navigation";
import { overlayEntries } from "./entries/overlays";
import type { ComponentEntry, GalleryCategory } from "./types";

export const registry: ComponentEntry[] = [
	...foundationEntries,
	...inputEntries,
	...navigationEntries,
	...feedbackEntries,
	...dataEntries,
	...overlayEntries,
];

export const entriesBySlug = new Map(registry.map((entry) => [entry.slug, entry]));

export function getEntry(slug: string | undefined): ComponentEntry | undefined {
	return slug ? entriesBySlug.get(slug) : undefined;
}

export function entriesByCategory(category: GalleryCategory): ComponentEntry[] {
	return registry.filter((entry) => entry.category === category);
}

export function entryNeighbours(slug: string): { previous?: ComponentEntry; next?: ComponentEntry } {
	const index = registry.findIndex((entry) => entry.slug === slug);
	if (index < 0) return {};
	return {
		previous: registry[index - 1],
		next: registry[index + 1],
	};
}
