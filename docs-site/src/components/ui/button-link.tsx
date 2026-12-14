import type { ReactNode } from "react";
import { Link, type LinkProps } from "react-router-dom";
import { buttonClasses, type ButtonSize, type ButtonVariant } from "./button";

export type ButtonLinkProps = LinkProps & {
	variant?: ButtonVariant;
	size?: ButtonSize;
	leading?: ReactNode;
	trailing?: ReactNode;
};

export function ButtonLink({ variant = "primary", size = "md", leading, trailing, children, className, ...props }: ButtonLinkProps) {
	return (
		<Link className={buttonClasses(variant, size, className)} {...props}>
			{leading}
			{children}
			{trailing}
		</Link>
	);
}
