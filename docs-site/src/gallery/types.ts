import type { ReactNode } from "react";

export type GalleryCategory = "Foundation" | "Inputs" | "Feedback" | "Navigation" | "Data display" | "Overlays";

export type PropDoc = {
	name: string;
	type: string;
	default?: string;
	description: string;
};

export type GalleryExample = {
	id: string;
	title: string;
	description?: string;
	code: string;
	render: () => ReactNode;
};

export type ComponentEntry = {
	slug: string;
	name: string;
	description: string;
	category: GalleryCategory;
	tags: string[];
	status?: "stable" | "new";
	examples: GalleryExample[];
	props: PropDoc[];
};

export const CATEGORIES: GalleryCategory[] = [
	"Foundation",
	"Inputs",
	"Navigation",
	"Feedback",
	"Data display",
	"Overlays",
];
