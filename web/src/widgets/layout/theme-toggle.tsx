import { Monitor, Moon, Sun } from 'lucide-react';
import { useTheme, type ThemeMode } from '@/shared/state/theme-context';
import { Button } from '@/shared/ui/button';
import { SimpleTooltip } from '@/shared/ui/tooltip';

const THEME_CYCLE: readonly ThemeMode[] = ['light', 'dark', 'system'];

export function ThemeToggle() {
    const { theme, setTheme } = useTheme();

    const cycleTheme = () => {
        const currentIndex = THEME_CYCLE.indexOf(theme);
        const nextTheme = THEME_CYCLE[(currentIndex + 1) % THEME_CYCLE.length] ?? 'system';
        setTheme(nextTheme);
    };

    const Icon = theme === 'dark' ? Moon : theme === 'light' ? Sun : Monitor;
    const label = `Theme: ${theme} (click to switch)`;

    return (
        <SimpleTooltip content={label}>
            <Button variant="secondary" size="icon" onClick={cycleTheme} aria-label={label}>
                <Icon className="size-4" aria-hidden="true" />
            </Button>
        </SimpleTooltip>
    );
}
