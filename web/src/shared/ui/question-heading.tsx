import type { ReactNode } from 'react';

interface QuestionHeadingProps {
    step: number;
    children: ReactNode;
}

/** A section title phrased as the question that section answers, numbered in reading order. */
export function QuestionHeading({ step, children }: QuestionHeadingProps) {
    return (
        <h2 className="flex items-baseline gap-2.5 text-lg font-semibold tracking-tight text-foreground">
            <span className="tabular text-base font-bold text-primary" aria-hidden>
                {step}
            </span>
            {children}
        </h2>
    );
}
